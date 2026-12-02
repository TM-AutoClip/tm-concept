using System.Globalization;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json.Nodes;
using TMConcept.Core.Speech;
using TMConcept.Core.Tools;
using TMConcept.Providers.Common;
using TMConcept.Providers.OpenAICompatible;

namespace TMConcept.Providers.Speech;

/// <summary>
/// OpenAI speech (<c>POST /v1/audio/speech</c>, WAV out) with the model chosen for the speech step and the key of that model. Only the
/// provider's own voices; no reference voice. The cost is the catalog price per character (an estimate; the API returns no usage). 0.1.72: the
/// channel's tone goes as <c>instructions</c> (<see cref="SpeechRequest.Instructions"/>) to the models that take them; the older tts-1 family
/// does not (<see cref="NoInstructionsPrefix"/>).
/// </summary>
public sealed class OpenAISpeechEngine(OpenAIProvider provider, ProviderHttp http, IWaveFile waves) : ISpeechEngine
{
    private static readonly string[] VoiceIds = ["alloy", "ash", "ballad", "coral", "echo", "fable", "nova", "onyx", "sage", "shimmer", "verse", "marin", "cedar"];

    /// <summary>The id start of the speech models without the <c>instructions</c> field (tts-1, tts-1-hd).</summary>
    public const string NoInstructionsPrefix = "tts-1";

    /// <summary>The longest instruction sent.</summary>
    public const int InstructionsMax = 1000;

    /// <inheritdoc />
    public bool TakesInstructions(Core.Models.CatalogModel model)
    {
        ArgumentNullException.ThrowIfNull(model);
        return !model.Id.StartsWith(NoInstructionsPrefix, StringComparison.Ordinal);
    }

    /// <summary>The request body; <paramref name="instructions"/> only for a model that takes them (empty = none).</summary>
    public static string Body(string model, string text, string voice, double speed, string instructions)
    {
        var body = new JsonObject
        {
            ["model"] = model,
            ["input"] = text,
            ["voice"] = VoiceIds.Contains(voice) ? voice : VoiceIds[0],
            ["response_format"] = "wav",
            ["speed"] = Math.Clamp(speed, 0.25, 4.0),
        };
        if (instructions.Length > 0 && !model.StartsWith(NoInstructionsPrefix, StringComparison.Ordinal))
        {
            body["instructions"] = instructions.Length <= InstructionsMax ? instructions : instructions[..InstructionsMax];
        }

        return body.ToJsonString();
    }

    /// <inheritdoc />
    public string Code => provider.Code;

    /// <inheritdoc />
    public string Name => "OpenAI";

    /// <inheritdoc />
    public bool IsLocal => false;

    /// <inheritdoc />
    public bool Ready => true;

    /// <inheritdoc />
    public bool Supports(string language) => true;

    /// <inheritdoc />
    public IReadOnlyList<SpeechVoice> Voices(string language) => VoiceIds.Select(v => new SpeechVoice(v, v)).ToList();

    /// <inheritdoc />
    public Task InstallAsync(bool agreed, IProgress<ToolProgress>? progress, CancellationToken cancellationToken) => Task.CompletedTask;

    /// <inheritdoc />
    public async Task<SpeechClip> SynthesizeAsync(SpeechRequest request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        var online = request.Online ?? throw new SpeechException("No online speech model was given.") { Code = "model" };
        var body = Body(online.Model.Id, request.Text, request.Voice, request.Speed, request.Instructions);
        var reply = await http.SendAsync(() =>
        {
            var message = new HttpRequestMessage(HttpMethod.Post, new Uri(provider.Address, "audio/speech"))
            {
                Content = new StringContent(body, Encoding.UTF8, "application/json"),
            };
            message.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("audio/wav"));
            provider.Authorize(message, online.Key.Secret);
            return message;
        }, provider.Call(online.Model.Id), online.Key.Secret, cancellationToken).ConfigureAwait(false);

        Directory.CreateDirectory(Path.GetDirectoryName(request.OutputWav)!);
        await File.WriteAllBytesAsync(request.OutputWav, reply.Body, cancellationToken).ConfigureAwait(false);
        long ms;
        try
        {
            ms = waves.DurationMs(request.OutputWav);
        }
        catch (InvalidDataException ex)
        {
            throw new SpeechException("The provider did not return a WAV file.", ex) { Code = "engine" };
        }

        var cost = request.Text.Length * online.Model.SpeechUsdPerMillionCharacters / 1_000_000m;
        return new SpeechClip(request.OutputWav, ms, request.Text.Length, decimal.Round(cost, 6, MidpointRounding.AwayFromZero), Code + "/" + online.Model.Id
            .ToString(CultureInfo.InvariantCulture));
    }
}

using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.Logging;
using TMConcept.Core.Keys;
using TMConcept.Core.Models;
using TMConcept.Core.Providers;
using TMConcept.Desktop.Dialogs;
using TMConcept.Desktop.Guides;
using TMConcept.Desktop.Localization;
using TMConcept.Desktop.Os;
using TMConcept.Providers.GoogleAuth;
using TMConcept.Providers.OAuth;

namespace TMConcept.Desktop.ViewModels;

/// <summary>
/// API keys: provider (from the registered list), label, masked key; a step-by-step guide per provider (open account → create key → paste →
/// "Test connection"); the test is a free request and shows ✓ or ✗; a new key is saved only when it passes (or when the provider has no free
/// test). A provider can have several keys. Keys stay in the encrypted database and go into a password-encrypted backup only when ticked.
/// The last entry of the provider list adds a local server (OpenAI-compatible) instead of a key (<see cref="Endpoint"/>). Google Cloud
/// (0.1.47, H3) has two ways: "Sign in with Google" with the user's own desktop client (<see cref="Google"/>, A) or the API key (C). A key
/// of a provider that lists the account's voices (ElevenLabs, H4) or its models (NVIDIA, plan 0.1.96) has them read in the background once
/// it is saved (<see cref="IKeySavedFollowUp"/>); a provider that lists its models also has "Refresh models" (<see cref="RefreshModelsCommand"/>).
/// Plan 0.1.97: a provider with a key sign-in (OpenRouter) also has "Connect with …" (<see cref="KeySignIn"/>, one panel per registered
/// <see cref="IKeySignIn"/>) above its key form; the key it gets is one more row of the list below. Plan 0.1.98: a provider with a
/// step-by-step guide (<see cref="IGuideCatalog"/>: the Gemini key tutorial, the Google Cloud own-project guide) has "Step-by-step guide"
/// (<see cref="OpenGuideCommand"/>, one step at a time in a window) and its notes (warnings) under the guide text.
/// </summary>
public sealed partial class KeysSettingsViewModel(IEnumerable<IProvider> providers, IApiKeyStore keys, IConfirmDialog confirm, IShellLauncher shell,
    IAppText text, TimeProvider clock, EndpointEditorViewModel endpoint, ILogger<KeysSettingsViewModel> logger, GoogleSignInViewModel google,
    IKeySavedFollowUp keySaved, IAccountModelLibrary accountModels, IEnumerable<IKeySignIn> keySignIns, IKeySignInViewModelFactory keySignInPanels,
    IGuideCatalog guides, IGuideDialog guideDialog)
    : SettingsSectionBase
{
    /// <inheritdoc />
    public override string TitleKey => "settings.keys";

    /// <inheritdoc />
    public override int Order => 20;

    /// <summary>Providers.</summary>
    public IReadOnlyList<ProviderOption> Providers { get; } =
        [.. providers.Select(p => new ProviderOption(p)), new ProviderOption(ModelProviders.Endpoint, text["keys.endpoint.provider"], null)];

    /// <summary>Adding a local server (shown when its entry is chosen).</summary>
    public EndpointEditorViewModel Endpoint { get; } = endpoint;

    /// <summary>"Sign in with Google" (Google Cloud).</summary>
    public GoogleSignInViewModel Google { get; } = google;

    /// <summary>
    /// The "Connect with …" panels, one for every registered key sign-in (plan 0.1.97: OpenRouter; another provider's sign-in only adds its
    /// class and its registration).
    /// </summary>
    public IReadOnlyList<IKeySignInViewModel> KeySignIns { get; } = [.. keySignIns.Select(keySignInPanels.Create)];

    /// <summary>The panel of the chosen provider's key sign-in; null when the provider has none.</summary>
    public IKeySignInViewModel? KeySignIn => KeySignIns.FirstOrDefault(p => p.Provider == Provider?.Code);

    /// <summary>The chosen provider can be connected with a sign-in that gives a key (OpenRouter): its panel shows above the key form.</summary>
    public bool IsKeySignIn => KeySignIn is not null;

    /// <summary>The local server entry is chosen: its form replaces the key fields.</summary>
    public bool IsEndpoint => Provider?.IsEndpoint ?? false;

    /// <summary>Google Cloud is chosen: the choice between "Sign in with Google" and the API key is shown.</summary>
    public bool IsGoogleCloud => Provider?.Code == GoogleCloudSignIn.ProviderCode;

    /// <summary>"Sign in with Google" is chosen for Google Cloud (otherwise its API key).</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsKey), nameof(IsSignIn), nameof(UseKey))]
    public partial bool UseSignIn { get; set; } = true;

    /// <summary>The API key is chosen for Google Cloud (the other radio button).</summary>
    public bool UseKey
    {
        get => !UseSignIn;
        set => UseSignIn = !value;
    }

    /// <summary>The sign-in form and its help are shown.</summary>
    public bool IsSignIn => IsGoogleCloud && UseSignIn;

    /// <summary>An online provider is chosen: the key fields and its key page are shown.</summary>
    public bool IsKey => !IsEndpoint && !IsSignIn;

    /// <summary>Saved keys.</summary>
    public ObservableCollection<ApiKeyRowViewModel> Keys { get; } = [];

    /// <summary>Provider of the new key.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Guide), nameof(Policy), nameof(IsEndpoint), nameof(IsKey), nameof(IsGoogleCloud), nameof(IsSignIn),
        nameof(ListsModels), nameof(KeySignIn), nameof(IsKeySignIn), nameof(HasGuide), nameof(GuideNotes), nameof(HasGuideNotes))]
    public partial ProviderOption? Provider { get; set; }

    /// <summary>The chosen provider lists the models of a key (NVIDIA): "Refresh models" is shown.</summary>
    public bool ListsModels => Provider?.Code is { } code && accountModels.Supports(code);

    /// <summary>The outcome of the last "Refresh models" (empty before one).</summary>
    [ObservableProperty]
    public partial string ModelsStatus { get; set; } = string.Empty;

    /// <summary>Label of the new key.</summary>
    [ObservableProperty]
    public partial string Label { get; set; } = string.Empty;

    /// <summary>The new key.</summary>
    [ObservableProperty]
    public partial string Secret { get; set; } = string.Empty;

    /// <summary>Running.</summary>
    [ObservableProperty]
    public partial bool Busy { get; set; }

    /// <summary>Guide of the chosen provider.</summary>
    public string Guide => Provider is null ? text["keys.guide.pick"] : text["keys.guide." + Provider.Code];

    /// <summary>The chosen provider has a step-by-step guide (plan 0.1.98): "Step-by-step guide" is shown.</summary>
    public bool HasGuide => guides.For(Provider?.Code) is not null;

    /// <summary>The notes of the chosen provider's guide in the current language (Gemini: the free tier and EEA lines); empty = none.</summary>
    public IReadOnlyList<string> GuideNotes => [.. (guides.For(Provider?.Code)?.NoteKeys ?? []).Select(k => text[k])];

    /// <summary>Whether the chosen provider's guide has notes.</summary>
    public bool HasGuideNotes => GuideNotes.Count > 0;

    /// <summary>Data use of the chosen provider (one line).</summary>
    public string Policy => Provider is null ? string.Empty : text["keys.policy." + Provider.Code];

    /// <inheritdoc />
    public override async Task ActivateAsync()
    {
        Provider ??= Providers.FirstOrDefault();
        Endpoint.Reload();
        await ReloadAsync().ConfigureAwait(true);
        await Google.ReloadAsync().ConfigureAwait(true);
        foreach (var panel in KeySignIns)
        {
            panel.Changed -= OnKeySignInChanged;
            panel.Changed += OnKeySignInChanged;
            await panel.ReloadAsync().ConfigureAwait(true);
        }

        // Google Cloud opens on the sign-in (A) unless only an API key is in use (C).
        UseSignIn = Google.SignedIn || Keys.All(k => k.Key.Provider != GoogleCloudSignIn.ProviderCode);
        await Endpoint.DetectAsync().ConfigureAwait(true);
    }

    /// <summary>Opens a server found on this computer (Ollama, LM Studio) in the form and lists its models.</summary>
    [RelayCommand]
    public async Task UseDetectedAsync(DetectedServerViewModel? row)
    {
        if (row is null)
        {
            return;
        }

        Provider = Providers.FirstOrDefault(p => p.IsEndpoint);
        await Endpoint.UseDetectedAsync(row).ConfigureAwait(true);
    }

    /// <summary>Opens a saved local server in the form (the local server entry is chosen, so its form shows) to change it.</summary>
    [RelayCommand]
    public void EditEndpoint(EndpointRowViewModel? row)
    {
        if (row is null)
        {
            return;
        }

        Provider = Providers.FirstOrDefault(p => p.IsEndpoint);
        Endpoint.Edit(row);
    }

    /// <summary>Tests the new key with the provider's free request and saves it only when it works (or when no free test exists: fal).</summary>
    [RelayCommand]
    public async Task AddAsync()
    {
        if (Provider is { IsEndpoint: true })
        {
            await Endpoint.SaveAsync().ConfigureAwait(true);
            return;
        }

        if (Provider?.Provider is not { } provider || Secret.Trim().Length < 8)
        {
            Status = text["keys.invalid"];
            return;
        }

        if (Busy)
        {
            return;
        }

        var key = new ApiKey
        {
            Provider = provider.Code,
            Label = Label.Trim().Length > 0 ? Label.Trim() : text["keys.default_label"],
            Secret = Secret.Trim(),
        };
        Busy = true;
        ConnectionTest result;
        try
        {
            result = await provider.TestAsync(key.Secret, CancellationToken.None).ConfigureAwait(true);
            logger.LogInformation("Key test of {Provider} before saving: {Code}", provider.Code, result.Code);
            if (!result.Ok)
            {
                logger.LogWarning("The key of {Provider} did not pass its test and was not saved ({Code})", provider.Code, result.Code);
                Status = "✗ " + text.Format("keys.test.failed", ProviderErrors.Text(text, result.Code)) + " " + text["keygate.not_saved"];
                return;
            }

            key.LastOkAtUtc = result.Code == "ok" ? clock.GetUtcNow() : null;
            await keys.SaveAsync(key, CancellationToken.None).ConfigureAwait(true);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            // The message never holds the key: it comes from the network or storage layer, which does not see the value.
            logger.LogError(ex, "An API key could not be tested or saved ({Provider})", key.Provider);
            Status = text.Format("error.generic", ex.Message);
            return;
        }
        finally
        {
            Busy = false;
        }

        logger.LogInformation("An API key was saved for {Provider}", key.Provider);
        _ = keySaved.Saved(key.Provider);
        Secret = string.Empty;
        Label = string.Empty;
        Status = result.Code == "ok" ? "✓ " + text["keys.test.ok"] : "• " + text["keys.test.untested"];
        await ReloadAsync().ConfigureAwait(true);
        if (Keys.FirstOrDefault(k => k.Key.Id == key.Id) is { } row)
        {
            row.Result = Status;
        }
    }

    /// <summary>Tests a saved key with a free request.</summary>
    [RelayCommand]
    public async Task TestAsync(ApiKeyRowViewModel? row)
    {
        if (row is null || Providers.FirstOrDefault(p => p.Code == row.Key.Provider)?.Provider is not { } provider)
        {
            return;
        }

        Busy = true;
        try
        {
            var result = await provider.TestAsync(row.Key.Secret, CancellationToken.None).ConfigureAwait(true);
            row.Failed = !result.Ok;
            logger.LogInformation("Key test of {Provider}: {Code}", row.Key.Provider, result.Code);
            row.Result = result.Code switch
            {
                "ok" => "✓ " + text["keys.test.ok"],
                "untested" => "• " + text["keys.test.untested"],
                _ => "✗ " + text.Format("keys.test.failed", ProviderErrors.Text(text, result.Code)),
            };
            if (result.Code == "ok")
            {
                await keys.MarkOkAsync(row.Key.Id, clock.GetUtcNow(), CancellationToken.None).ConfigureAwait(true);
            }
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            logger.LogError(ex, "Key test failed");
            row.Failed = true;
            row.Result = "✗ " + text.Format("error.generic", ex.Message);
        }
        finally
        {
            Busy = false;
        }
    }

    /// <summary>Deletes a key after a confirmation.</summary>
    [RelayCommand]
    public async Task DeleteAsync(ApiKeyRowViewModel? row)
    {
        if (row is null)
        {
            return;
        }

        var answer = await confirm.AskAsync(text["keys.delete.title"], text.Format("keys.delete.message", row.ProviderName, row.Label),
            text["common.delete"], danger: true).ConfigureAwait(true);
        if (answer.Confirmed)
        {
            await keys.DeleteAsync(row.Key.Id, CancellationToken.None).ConfigureAwait(true);
            logger.LogInformation("An API key of {Provider} was deleted", row.Key.Provider);
            Keys.Remove(row);
        }
    }

    /// <summary>Shows the chosen provider's step-by-step guide (plan 0.1.98) one step at a time.</summary>
    [RelayCommand]
    public async Task OpenGuideAsync()
    {
        if (guides.For(Provider?.Code) is { } guide)
        {
            await guideDialog.ShowAsync(guide).ConfigureAwait(true);
        }
    }

    /// <summary>Opens the provider's key page in the browser.</summary>
    [RelayCommand]
    private void OpenKeyPage()
    {
        if (Provider?.Provider is not { } provider)
        {
            return;
        }

        try
        {
            shell.Open(provider.KeyPage);
        }
        catch (Exception ex) when (ex is System.ComponentModel.Win32Exception or InvalidOperationException)
        {
            Status = text.Format("error.generic", ex.Message);
        }
    }

    /// <summary>
    /// "Refresh models" (plan 0.1.96): reads the model list of the chosen provider again with its key and says how many models it lists, or
    /// why it could not and what is offered now (the last list read, or only the built-in models when no list was ever read).
    /// </summary>
    [RelayCommand]
    public async Task RefreshModelsAsync()
    {
        if (Provider?.Code is not { } code || !accountModels.Supports(code) || Busy)
        {
            return;
        }

        Busy = true;
        try
        {
            ModelsStatus = "… " + text["keys.models.reading"];
            var result = await accountModels.RefreshAsync(code, CancellationToken.None).ConfigureAwait(true);
            ModelsStatus = result.Ok
                ? "✓ " + text.Format("keys.models.read", result.Count)
                : "✗ " + (result.Code == "key"
                    ? text["keys.models.no_key"]
                    : text.Format(result.Kept ? "keys.models.failed" : "keys.models.failed_none", ProviderErrors.Text(text, result.Code)));
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            // The list could not be saved (the database): said here, the last list stays.
            logger.LogError(ex, "The model list of {Provider} could not be refreshed", code);
            ModelsStatus = "✗ " + text.Format("error.generic", ex.Message);
        }
        finally
        {
            Busy = false;
        }
    }

    /// <summary>The connection's key row was written or deleted: the list reads again.</summary>
    private async void OnKeySignInChanged(object? sender, EventArgs e)
    {
        try
        {
            await ReloadAsync().ConfigureAwait(true);
        }
        catch (Exception ex) when (ex is not OutOfMemoryException)
        {
            logger.LogError(ex, "The key list could not be read again after the connection changed");
        }
    }

    private async Task ReloadAsync()
    {
        Keys.Clear();
        foreach (var key in await keys.ListAsync(null, CancellationToken.None).ConfigureAwait(true))
        {
            var name = Providers.FirstOrDefault(p => p.Code == key.Provider)?.Name ?? key.Provider;
            Keys.Add(new ApiKeyRowViewModel(key, name)
            {
                Result = key.LastOkAtUtc is { } ok ? "✓ " + ok.ToLocalTime().ToString("g", text.Culture) : string.Empty,
            });
        }
    }
}

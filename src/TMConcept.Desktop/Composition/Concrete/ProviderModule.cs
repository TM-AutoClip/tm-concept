using System.Diagnostics.CodeAnalysis;
using Microsoft.Extensions.DependencyInjection;
using TMConcept.Core.Chat;
using TMConcept.Core.Costs;
using TMConcept.Core.Endpoints;
using TMConcept.Core.Models;
using TMConcept.Core.Providers;
using TMConcept.Core.Security;
using TMConcept.Providers.Anthropic;
using TMConcept.Providers.Catalog;
using TMConcept.Providers.Chat;
using TMConcept.Providers.Common;
using TMConcept.Providers.Endpoints;
using TMConcept.Providers.Fal;
using TMConcept.Providers.OpenAICompatible;

namespace TMConcept.Desktop.Composition;

/// <summary>
/// Registers the online providers (one class each; a new provider = one more line here and its catalog file), the catalog, cost math and the
/// step model resolver. 0.1.88 (big classes 3): was the static ProviderServices; now one of the app container's modules.
/// </summary>
public sealed class ProviderModule : IServiceModule
{
    /// <inheritdoc />
    public void Register(IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);
        services.AddSingleton(ProviderTransport.Network);
        services.AddSingleton<ProviderHttp>();
        // Plan 0.1.96: the providers take the contract (they use only its ProviderCall requests).
        services.AddSingleton<IProviderHttp>(s => s.GetRequiredService<ProviderHttp>());
        services.AddSingleton<Providers.Pricing.IPriceCheck, Providers.Pricing.PriceCheck>();
        services.AddSingleton<Providers.Pricing.PriceUpdater>();
        services.AddSingleton<Providers.Speech.ISpeechAudioWriter, Providers.Speech.SpeechAudioWriter>();
        services.AddSingleton<ICostCalculator, CostCalculator>();
        services.AddSingleton<IStepModelResolver, StepModelResolver>();
        // 0.1.86 (code layout 3): the key of a step's model comes from the source of its origin, one class each (no if-chain on the origin).
        services.AddSingleton<IProviderSignIns, ProviderSignIns>();
        services.AddSingleton<IOriginKeySource, LocalKeySource>();
        services.AddSingleton<IOriginKeySource, AppOllamaKeySource>();
        services.AddSingleton<IOriginKeySource, EndpointKeySource>();
        services.AddSingleton<IOriginKeySource, OnlineKeySource>();
        // Every chat call: first the person image guard (plan 0.1.95: a person photo never reaches a free-tier model by default, nor one whose
        // terms forbid it; nothing is sent or paid when it refuses), then a graphics card lease (one local model on the card at a time,
        // 0.1.17), then the watch for "not found for account" (the model is greyed for that key). The guard IS the app's chat factory: an
        // architecture test checks that nothing reaches the raw factory or a transport around it.
        services.AddSingleton<ChatClientFactory>();
        services.AddSingleton<IModelTerms, NvidiaTrialModelTerms>();
        // Plan 0.1.98: the Gemini API's free tier (a face is asked about each time; the same models are paid with a billed key).
        services.AddSingleton<IModelTerms, GeminiFreeTierModelTerms>();
        services.AddSingleton<IModelTermsCatalog, ModelTermsCatalog>();
        services.AddSingleton<IPersonImageGuard>(s => new PersonImageGuard(
            new LeasedChatClientFactory(new AccessMarkingChatClientFactory(s.GetRequiredService<ChatClientFactory>(), s.GetRequiredService<IModelAccessStore>(),
                s.GetRequiredService<Microsoft.Extensions.Logging.ILogger<AccessMarkingChatClientFactory>>()),
                s.GetRequiredService<IGpuCoordinator>()),
            s.GetRequiredService<IModelTermsCatalog>(), s.GetRequiredService<Microsoft.Extensions.Logging.ILogger<PersonImageGuard>>()));
        services.AddSingleton<IChatClientFactory>(s => s.GetRequiredService<IPersonImageGuard>());

        // Plan 0.1.95: a model its provider retired (its date, or the repository catalog's list) is offered nowhere.
        services.AddSingleton<ModelRetirement>();
        services.AddSingleton<IRetiredModelList>(s => s.GetRequiredService<ModelRetirement>());
        services.AddSingleton<IModelRetirement>(s => s.GetRequiredService<ModelRetirement>());
        AddChat<AnthropicProvider>(services);
        AddChat<OpenAIProvider>(services);
        // Plan 0.1.97: a request to a free OpenRouter model falls back only to free models of the last free list read.
        services.AddSingleton<IFreeModelFallbacks, OpenRouterFreeFallbacks>();
        AddChat<OpenRouterProvider>(services);
        AddChat<ZaiProvider>(services);
        AddChat<MistralProvider>(services);
        AddChat<DeepSeekProvider>(services);
        // Plan 0.1.96: NVIDIA's API lists the models of the user's key; the lists are kept, read again after a key is saved and on "Refresh
        // models", and the catalog offers them (known facts and the template for the others come from Catalogs/nvidia.json).
        // Plan 0.1.97: one reader of OpenAI-shaped model lists (NVIDIA's models of a key, OpenRouter's free models).
        services.AddSingleton<IModelListReader, ModelListReader>();
        AddChat<NvidiaProvider>(services);
        services.AddSingleton<IAccountModelSource>(s => s.GetRequiredService<NvidiaProvider>());
        // Plan 0.1.97: OpenRouter's free models (GET /api/v1/models, only ":free" text models), offered by Catalogs/openrouter.json's template.
        services.AddSingleton<IAccountModelSource, OpenRouterFreeModels>();
        services.AddSingleton<AccountModelLibrary>();
        services.AddSingleton<IAccountModelLibrary>(s => s.GetRequiredService<AccountModelLibrary>());
        services.AddSingleton<IAccountModelList>(s => s.GetRequiredService<AccountModelLibrary>());
        services.AddSingleton<Core.Keys.IAccountListLibrary>(s => s.GetRequiredService<AccountModelLibrary>());
        services.AddSingleton<Core.Keys.IKeySavedFollowUp, Core.Keys.AccountListFollowUp>();
        services.AddSingleton<IAccountCatalogModels, AccountCatalogModels>();
        AddProvider<FalProvider>(services);
        // 0.1.35: speech-only providers (their engines are registered with the other voices). Plan 0.1.98: the Gemini API's key also
        // chats (GeminiChatClient, Gemini's own format); its free-tier models are marked freeTier in Catalogs/google.json.
        AddChat<Providers.Google.GoogleProvider>(services);
        AddProvider<Providers.Speech.GoogleCloudProvider>(services);
        AddProvider<Providers.Speech.ElevenLabsProvider>(services);
        // 0.1.47 (C6, H3): "Sign in with Google" for Google Cloud Text-to-Speech with the user's own desktop client (the API key stays).
        services.AddSingleton<Providers.GoogleAuth.GoogleTokenClient>();
        services.AddSingleton<Providers.GoogleAuth.IGoogleTokenClient>(s => s.GetRequiredService<Providers.GoogleAuth.GoogleTokenClient>());
        services.AddSingleton<Providers.GoogleAuth.IGoogleOAuthClientFile, Providers.GoogleAuth.GoogleOAuthClientFile>();
        services.AddSingleton<Providers.GoogleAuth.GoogleCloudSignIn>();
        services.AddSingleton<Core.Keys.IProviderSignIn>(s => s.GetRequiredService<Providers.GoogleAuth.GoogleCloudSignIn>());
        // Plan 0.1.97: "Connect with OpenRouter" (OAuth PKCE on a one-time loopback address); the key it gets is one row of the key store.
        services.AddSingleton<Providers.OAuth.IRedirectQuery, Providers.OAuth.RedirectQuery>();
        services.AddSingleton<Providers.OAuth.ILoopbackListenerFactory, Providers.OAuth.LoopbackListenerFactory>();
        services.AddSingleton<Providers.OAuth.IKeySignIn, Providers.OAuth.OpenRouterKeySignIn>();
        services.AddSingleton<Providers.Embeddings.IEmbeddingTransport, Providers.Embeddings.OpenAIEmbeddings>();
        services.AddSingleton<Providers.Embeddings.IEmbeddingTransport, Providers.Embeddings.OpenRouterEmbeddings>();
        services.AddSingleton<Providers.Embeddings.EmbeddingService>();
        services.AddSingleton<Core.Duplicates.IEmbeddingService>(s => new Core.Duplicates.LeasedEmbeddingService(
            s.GetRequiredService<Providers.Embeddings.EmbeddingService>(), s.GetRequiredService<IGpuCoordinator>()));

        // Local servers (package B): user-added OpenAI-compatible endpoints. The catalog is the embedded one plus their models; one chat
        // transport serves every server (codes endpoint:<id>) and also tests a server's address (GET models).
        services.AddSingleton(EndpointTransport.Network);
        services.AddSingleton<IEndpointRegistry, EndpointRegistry>();
        services.AddSingleton<ILocalServerSync, LocalServerSync>();
        services.AddSingleton<EmbeddedModelCatalog>();
        services.AddSingleton<IEmbeddedModelCatalog>(s => s.GetRequiredService<EmbeddedModelCatalog>());
        services.AddSingleton<IModelCatalog, MergedModelCatalog>();
        // 0.1.83: one class per server kind (Generic, Ollama, LM Studio); the transport looks them up by the saved kind.
        services.AddSingleton<ILocalServerKind, GenericServerKind>();
        services.AddSingleton<ILocalServerKind, OllamaServerKind>();
        services.AddSingleton<ILocalServerKind, LmStudioServerKind>();
        services.AddSingleton<EndpointChatTransport>();
        services.AddSingleton<IChatTransport>(s => s.GetRequiredService<EndpointChatTransport>());
        services.AddSingleton<IEndpointProbe>(s => s.GetRequiredService<EndpointChatTransport>());
        services.AddSingleton<ILocalModelSource, EndpointModelSource>();

        // Ollama and LM Studio (0.1.17): their models leave the graphics card when another local model needs it.
        services.AddSingleton<IEndpointModelControl, OllamaModelControl>();
        services.AddSingleton<IEndpointModelControl, LmStudioModelControl>();

        // 0.1.20: the app's own Ollama copy: its API (only ever at the address of the app's own server) and the chat of its models.
        services.AddSingleton<Providers.AppOllama.AppOllamaApi>();
        services.AddSingleton<Core.AppOllama.IAppOllamaApi>(s => s.GetRequiredService<Providers.AppOllama.AppOllamaApi>());
        services.AddSingleton<IChatTransport, Providers.AppOllama.AppOllamaChatTransport>();

        // What they still hold from before (an earlier run, LM Studio's untimed load) is freed before the first graphics card lease.
        services.AddSingleton<IResidentModelSweep, EndpointResidentSweep>();
    }

    /// <summary>A provider without chat.</summary>
    private static void AddProvider<[DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicConstructors)] T>(IServiceCollection services)
        where T : class, IProvider
    {
        services.AddSingleton<T>();
        services.AddSingleton<IProvider>(s => s.GetRequiredService<T>());
    }

    private static void AddChat<[DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicConstructors)] T>(IServiceCollection services)
        where T : class, IProvider, IChatTransport
    {
        AddProvider<T>(services);
        services.AddSingleton<IChatTransport>(s => s.GetRequiredService<T>());
    }
}

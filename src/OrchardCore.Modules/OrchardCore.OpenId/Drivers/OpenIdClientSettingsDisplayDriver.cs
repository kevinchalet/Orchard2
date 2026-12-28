using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Localization;
using OrchardCore.DisplayManagement.Entities;
using OrchardCore.DisplayManagement.Handlers;
using OrchardCore.DisplayManagement.Views;
using OrchardCore.Environment.Shell;
using OrchardCore.OpenId.Services;
using OrchardCore.OpenId.Settings;
using OrchardCore.OpenId.ViewModels;
using OrchardCore.Settings;

namespace OrchardCore.OpenId.Drivers;

public sealed class OpenIdClientSettingsDisplayDriver : SiteDisplayDriver<OpenIdClientSettings>
{
    private readonly IShellReleaseManager _shellReleaseManager;
    private readonly IAuthorizationService _authorizationService;
    private readonly IHttpContextAccessor _httpContextAccessor;
    private readonly IOpenIdClientService _clientService;
    private readonly IDataProtectionProvider _dataProtectionProvider;
    private readonly IServiceProvider _serviceProvider;

    internal readonly IStringLocalizer S;

    protected override string SettingsGroupId
        => "OrchardCore.OpenId.Client";

    public OpenIdClientSettingsDisplayDriver(
        IShellReleaseManager shellReleaseManager,
        IAuthorizationService authorizationService,
        IOpenIdClientService clientService,
        IHttpContextAccessor httpContextAccessor,
        IDataProtectionProvider dataProtectionProvider,
        IServiceProvider serviceProvider,
        IStringLocalizer<OpenIdClientSettingsDisplayDriver> stringLocalizer)
    {
        _shellReleaseManager = shellReleaseManager;
        _authorizationService = authorizationService;
        _clientService = clientService;
        _httpContextAccessor = httpContextAccessor;
        _dataProtectionProvider = dataProtectionProvider;
        _serviceProvider = serviceProvider;
        S = stringLocalizer;
    }

    public override async Task<IDisplayResult> EditAsync(ISite site, OpenIdClientSettings settings, BuildEditorContext context)
    {
        var user = _httpContextAccessor.HttpContext?.User;
        if (!await _authorizationService.AuthorizeAsync(user, OpenIdPermissions.ManageClientSettings))
        {
            return null;
        }

        context.AddTenantReloadWarningWrapper();

        return Combine(OpenIdClientSettingsEditor.BuildEditorShapes(this, settings, _serviceProvider, "2")
            .Select(shape => shape.OnGroup(SettingsGroupId)));
    }

    public override async Task<IDisplayResult> UpdateAsync(ISite site, OpenIdClientSettings settings, UpdateEditorContext context)
    {
        var user = _httpContextAccessor.HttpContext?.User;
        if (!await _authorizationService.AuthorizeAsync(user, OpenIdPermissions.ManageClientSettings))
        {
            return null;
        }

        var model = new OpenIdClientSettingsViewModel();
        await context.Updater.TryUpdateModelAsync(model, Prefix);

        await OpenIdClientSettingsEditor.UpdateAsync(
            model,
            settings,
            context.Updater.ModelState,
            Prefix,
            _serviceProvider,
            _dataProtectionProvider,
            S);

        OpenIdClientSettingsEditor.AddErrors(await _clientService.ValidateSettingsAsync(settings), context.Updater.ModelState, Prefix);

        _shellReleaseManager.RequestRelease();

        return await EditAsync(site, settings, context);
    }

    private static void PopulateViewModel(OpenIdClientSettings settings, OpenIdClientSettingsViewModel model)
    {
        model.DisplayName = settings.DisplayName;
        model.Scopes = settings.Scopes != null ? string.Join(" ", settings.Scopes) : null;
        model.Authority = settings.Authority?.AbsoluteUri;
        model.CallbackPath = settings.CallbackPath;
        model.ClientId = settings.ClientId;
        model.ClientSecret = SecretInputViewModel.Create(settings.ClientSecret, settings.ClientSecretSecretName);
        model.SignedOutCallbackPath = settings.SignedOutCallbackPath;
        model.SignedOutRedirectUri = settings.SignedOutRedirectUri;
        model.ResponseMode = settings.ResponseMode;
        model.StoreExternalTokens = settings.StoreExternalTokens;
        model.PushedAuthorizationBehavior = settings.PushedAuthorizationBehavior;

        if (settings.ResponseType == OpenIdConnectResponseType.Code)
        {
            model.UseCodeFlow = true;
        }
        else if (settings.ResponseType == OpenIdConnectResponseType.CodeIdToken)
        {
            model.UseCodeIdTokenFlow = true;
        }
        else if (settings.ResponseType == OpenIdConnectResponseType.CodeIdTokenToken)
        {
            model.UseCodeIdTokenTokenFlow = true;
        }
        else if (settings.ResponseType == OpenIdConnectResponseType.CodeToken)
        {
            model.UseCodeTokenFlow = true;
        }
        else if (settings.ResponseType == OpenIdConnectResponseType.IdToken)
        {
            model.UseIdTokenFlow = true;
        }
        else if (settings.ResponseType == OpenIdConnectResponseType.IdTokenToken)
        {
            model.UseIdTokenTokenFlow = true;
        }

        model.Parameters = JConvert.SerializeObject(settings.Parameters, JOptions.CamelCase);
    }
}

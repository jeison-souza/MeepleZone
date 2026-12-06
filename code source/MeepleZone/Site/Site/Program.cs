using MeepleZone.Domaines.Amitie.Extensions;
using MeepleZone.Domaines.Collection.Extensions;
using MeepleZone.Domaines.Compte;
using MeepleZone.Domaines.Compte.Extensions;
using MeepleZone.Site.Authentification;
using MeepleZone.Site.Authentification.Actualisation;
using MeepleZone.Site.Authentification.Extensions;
using MeepleZone.Site.Authentification.Liaison;
using MeepleZone.Site.Authentification.PhotoConnexion;
using MeepleZone.Site.Authentification.Suppression;
using MeepleZone.Site.BaseDonnees;
using MeepleZone.Site.Components;
using MeepleZone.Site.Extensions;
using MeepleZone.Site.Photos;
using MeepleZone.Site.Versionnage;
using MeepleZone.Systeme.Donnees.BaseDonnees;
using MeepleZone.Systeme.Donnees.Extensions;
using MeepleZone.Systeme.Images.Extensions;
using MeepleZone.Systeme.Interfaces;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication.Google;
using Microsoft.AspNetCore.Authentication.MicrosoftAccount;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using MudBlazor.Services;
using System;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddMudServices();

// Version inscrite à la compilation, lue par la route /version et par le pied du menu latéral.
builder.Services.AddSingleton(InformationsVersion.Lire(typeof(Program).Assembly));

// Production : proxy inverse (en-têtes transmis), clés de protection des données conservées entre les redémarrages et
// cookie antiforgery réservé au HTTPS.
builder.Services
    .ConfigurerEnTetesTransmis(builder.Configuration)
    .ConfigurerProtectionDonnees(builder.Configuration)
    .ConfigurerAntiforgery();

builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents()
    .AddInteractiveWebAssemblyComponents();

// Fournit l'état d'authentification aux composants (AuthorizeView, AuthorizeRouteView).
builder.Services.AddCascadingAuthenticationState();

builder.Services
    .AddAuthorization()
    .AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        // Une page protégée ouverte sans connexion mène à la page de connexion, avec l'adresse d'origine.
        options.LoginPath = "/connexion-requise";
        options.ReturnUrlParameter = "retour";
    })
    .AddGoogle(options =>
    {
        builder.Configuration.GetSection("Authentication:Google").Bind(options);
        options.ProposerChoixDuCompte();
        options.Events.OnRemoteFailure = GestionEchecConnexion.Traiter;
        options.Events.OnAccessDenied = GestionEchecConnexion.TraiterRefus;
        options.Events.OnCreatingTicket = GestionConnexionCompte.Traiter;
        options.Events.OnTicketReceived = GestionRetourFournisseur.Traiter;
    })
    .AddMicrosoftAccount(options =>
    {
        builder.Configuration.GetSection("Authentication:Microsoft").Bind(options);
        options.ConfigurerRevendications();
        options.ProposerChoixDuCompte();
        options.Events.OnRemoteFailure = GestionEchecConnexion.Traiter;
        options.Events.OnAccessDenied = GestionEchecConnexion.TraiterRefus;
        options.Events.OnCreatingTicket = GestionConnexionCompte.Traiter;
        options.Events.OnTicketReceived = GestionRetourFournisseur.Traiter;
    });

builder.Services.AddOptions<GoogleOptions>(GoogleDefaults.AuthenticationScheme)
    .Validate(o => !string.IsNullOrWhiteSpace(o.ClientId) && !string.IsNullOrWhiteSpace(o.ClientSecret),
              "Authentication:Google : ClientId ou ClientSecret manquant.")
    .ValidateOnStart();

builder.Services.AddOptions<MicrosoftAccountOptions>(MicrosoftAccountDefaults.AuthenticationScheme)
    .Validate(o => !string.IsNullOrWhiteSpace(o.ClientId) && !string.IsNullOrWhiteSpace(o.ClientSecret),
              "Authentication:Microsoft : ClientId ou ClientSecret manquant.")
    .ValidateOnStart();

// Identité de la session, requise par les gestionnaires des domaines Collection et Compte.
builder.Services.AddScoped<IUtilisateurCourant, UtilisateurCourant>();

// Un par circuit : le profil prévient le menu quand la photo change.
builder.Services.AddScoped<SuiviPhotoProfil>();

// Photo reçue d'un fournisseur, en attente de son recadrage dans le profil.
builder.Services.AddMemoryCache();
builder.Services.AddSingleton<PhotosEnAttente>();

// IUtilisateurCourant lit l'utilisateur de la requête quand il n'y a pas de circuit Blazor (retour du fournisseur OAuth).
builder.Services.AddHttpContextAccessor();

// Lien de vérification du courriel et son envoi (Resend quand une clé est configurée).
builder.Services.AjouterVerificationCourriel(builder.Configuration, builder.Environment);

builder.Services
    .AjouterSystemeDonnees(builder.Configuration.GetConnectionString("MeepleZone") ?? throw new InvalidOperationException("ConnectionStrings:MeepleZone manquant."))
    .ConfigurerParametresVerificationCourriel(builder.Configuration)
    .AjouterTraitementImages()
    .AjouterDomaineCompte()
    .AjouterDomaineCollection()
    .ConfigurerParametresAmitie(builder.Configuration)
    .AjouterDomaineAmitie();

var app = builder.Build();

// La base est mise à jour avant que l'application accepte des requêtes, avec le rôle de déploiement.
var chaineMigration = ConfigurationMigration.LireChaineConnexion(app.Configuration, app.Environment);
if (chaineMigration is null)
{
    app.Logger.LogWarning(
        "ConnectionStrings:{NomChaine} manquant : les migrations ne sont pas appliquées au démarrage.",
        ConfigurationMigration.NomChaine);
}
else
{
    await MigrateurBaseDonnees.MigrerAsync(chaineMigration, app.Logger);
}

// Doit venir en premier : le schéma (https) et l'adresse doivent être corrigés avant HSTS, la redirection HTTPS et l'authentification.
app.UseForwardedHeaders();

// Avant le reste du pipeline : les fichiers statiques, les pages et la page d'erreur portent ces en-têtes.
app.UtiliserEnTetesSecurite();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseWebAssemblyDebugging();
}
else
{
    app.UseExceptionHandler("/erreur", createScopeForErrors: true);
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

app.UseStatusCodePagesWithReExecute("/introuvable", createScopeForStatusCodePages: true);
app.LimiterPagesDeStatutALaLecture();
app.UseHttpsRedirection();

app.UseAuthentication()
   .UseAuthorization();

app.UseAntiforgery();

app.MapStaticAssets();
app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode()
    .AddInteractiveWebAssemblyRenderMode()
    .AddAdditionalAssemblies(typeof(MeepleZone.Site.Client._Imports).Assembly);

// (Endpoints)
// Anonyme : le pipeline de déploiement l'interroge sans session.
app.MapGet(GestionVersion.Route, (HttpResponse reponse, InformationsVersion version) => GestionVersion.Traiter(reponse, version))
    .AllowAnonymous();

// Photos de profil : une session est exigée, puis le domaine vérifie le droit de voir la photo demandée.
app.MapGet(GestionPhoto.Route, (Guid photoId, HttpResponse reponse, IDomaineCompte domaine) => GestionPhoto.Traiter(photoId, reponse, domaine))
    .RequireAuthorization();

// L'adresse de retour passe toujours par UrlRetour : seul un chemin local du site est accepté.
app.MapGet("/connexion/Google", (string? retour, string? creation) => Results.Challenge(ProprietesConnexion.Creer(retour, creation), [GoogleDefaults.AuthenticationScheme]));
app.MapGet("/connexion/Microsoft", (string? retour, string? creation) => Results.Challenge(ProprietesConnexion.Creer(retour, creation), [MicrosoftAccountDefaults.AuthenticationScheme]));

// Liaison d'un fournisseur à un compte déjà connecté (sans session, le cookie mène à /connexion-requise). Un fournisseur hors de la liste donne 404.
app.MapGet("/liaison/{fournisseur}", (string fournisseur) =>
        FournisseursConnexion.Trouver(fournisseur) is { } connu
            ? Results.Challenge(GestionLiaisonCompte.CreerProprietes(), [connu.Nom])
            : Results.NotFound())
    .RequireAuthorization();

// Photo d'une connexion liée, demandée depuis le profil : seul le retour vérifie que la connexion est celle de la session.
app.MapGet(GestionPhotoConnexion.Route, (string fournisseur, Guid connexionId, IDomaineCompte domaine) =>
        GestionPhotoConnexion.Demander(fournisseur, connexionId, domaine))
    .RequireAuthorization();

// Refait le cookie avec le nom et le courriel actuels de la base (appelée après un changement de nom).
app.MapGet(GestionActualisationIdentite.Route, (HttpContext http, IDomaineCompte domaine) => GestionActualisationIdentite.Traiter(http, domaine))
    .RequireAuthorization();

// Suppression du compte : le paramètre de formulaire fait valider le jeton antiforgery; le code d'amitié tapé est revérifié ici.
app.MapPost("/compte/suppression", (IFormCollection formulaire, IDomaineCompte domaine, ILoggerFactory fabrique) =>
        GestionSuppressionCompte.Traiter(
            formulaire[GestionSuppressionCompte.ChampConfirmation].ToString(),
            domaine,
            fabrique.CreateLogger(typeof(GestionSuppressionCompte))))
    .RequireAuthorization();

// Le paramètre de formulaire fait valider le jeton antiforgery par l'intergiciel : sans jeton, la requête est refusée (400).
app.MapPost("/deconnexion", (IFormCollection _) => Results.SignOut(new AuthenticationProperties { RedirectUri = "/" }, [CookieAuthenticationDefaults.AuthenticationScheme]));

app.Run();

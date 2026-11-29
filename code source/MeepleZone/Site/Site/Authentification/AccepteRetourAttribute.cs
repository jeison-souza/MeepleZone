using System;

namespace MeepleZone.Site.Authentification;

/// <summary>
/// Marque une page publique où il est utile de revenir après une connexion. Les pages protégées l'acceptent déjà;
/// toute autre page renvoie à l'accueil.
/// </summary>
[AttributeUsage(AttributeTargets.Class, Inherited = false)]
public sealed class AccepteRetourAttribute : Attribute
{
}

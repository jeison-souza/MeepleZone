using MeepleZone.Systeme.Courriel.Contrats;
using System;

namespace MeepleZone.Site.Courriels;

/// <param name="adresseSite">
/// Adresse du site, lue dans la configuration (jamais dans la requête). Elle n'est absente que si aucun envoi n'est
/// possible : les liens restent alors relatifs et ne partent pas.
/// </param>
public class LiensAmitie(Uri? adresseSite) : ILiensAmitie
{
    private readonly string? _origine = adresseSite?.GetLeftPart(UriPartial.Authority);

    public string Amis()
    {
        return $"{_origine}/amis";
    }

    public string Profil()
    {
        return $"{_origine}/profil";
    }
}

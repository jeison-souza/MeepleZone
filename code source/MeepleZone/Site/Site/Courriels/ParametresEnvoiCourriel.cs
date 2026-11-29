using System;

namespace MeepleZone.Site.Courriels;

/// <summary>
/// Réglages d'un envoi réel : l'expéditeur des courriels et l'adresse du site placée dans les liens.
/// </summary>
public record ParametresEnvoiCourriel(string Expediteur, Uri AdresseSite);

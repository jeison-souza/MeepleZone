using System;
using MeepleZone.Domaines.Amitie.Contrats.Enums;

namespace MeepleZone.Domaines.Amitie.Contrats.Modeles;

/// <summary>
/// <paramref name="NomDestinataire"/> et <paramref name="PhotoId"/> ne sont renseignés que pour une demande par code
/// d'amitié encore affichée « en attente » (ADR 0019).
/// </summary>
public sealed record DemandeEnvoyeeDto(
    Guid Id,
    string? CodeSaisi,
    string? CourrielSaisi,
    StatutDemandeEnvoyee Statut,
    DateTimeOffset CreeLe,
    string? NomDestinataire,
    Guid? PhotoId
);

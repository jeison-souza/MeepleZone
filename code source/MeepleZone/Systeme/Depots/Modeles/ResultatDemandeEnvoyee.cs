using MeepleZone.Systeme.Entites;
using System;

namespace MeepleZone.Systeme.Depots.Modeles;

/// <summary>
/// Demande envoyée, avec le nom et la photo du compte auquel elle est rattachée, s'il y en a un. Le dépôt les retourne
/// toujours : la logique d'affaires décide s'ils peuvent être montrés.
/// </summary>
public sealed record ResultatDemandeEnvoyee(DemandeAmitie Demande, string? NomDestinataire, Guid? PhotoId);

using MeepleZone.Domaines.Compte.Contrats.Enums;
using System;

namespace MeepleZone.Domaines.Compte.Contrats.Modeles;

/// <summary><paramref name="PhotoId"/> n'est renseigné que si la photo a été modifiée.</summary>
public sealed record ModifierPhotoReponse(StatutModificationPhoto Statut, Guid? PhotoId);

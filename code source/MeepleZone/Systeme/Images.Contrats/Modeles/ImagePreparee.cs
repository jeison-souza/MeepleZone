using MeepleZone.Systeme.Images.Contrats.Enums;

namespace MeepleZone.Systeme.Images.Contrats.Modeles;

/// <summary>
/// Résultat de la préparation d'une image. <paramref name="Contenu"/> et <paramref name="TypeContenu"/> ne sont
/// renseignés que si le statut est <see cref="StatutPreparationImage.Preparee"/>.
/// </summary>
public record ImagePreparee(StatutPreparationImage Statut, byte[]? Contenu, string? TypeContenu);

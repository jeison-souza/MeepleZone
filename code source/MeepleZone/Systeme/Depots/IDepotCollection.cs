using MeepleZone.Systeme.Depots.Enums;
using MeepleZone.Systeme.Depots.Modeles;
using MeepleZone.Systeme.Entites;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace MeepleZone.Systeme.Depots;

public interface IDepotCollection
{
    /// <summary>
    /// Liste les possessions de la personne (jeu chargé), triées par nom, avec la recherche et le filtre optionnels.
    /// </summary>
    Task<PageDeResultats<ResultatPossession>> ListerPossessionsAsync(Guid utilisateurId, string? recherche, FiltrePossessions? filtre, int saut, int prendre);

    /// <summary>
    /// Comme <see cref="ListerPossessionsAsync"/>, mais limitée aux jeux validés : ce que les amis d'une personne peuvent voir.
    /// L'appelant vérifie d'abord l'accès avec <see cref="TrouverNomAmiPartageantAsync"/>.
    /// </summary>
    Task<PageDeResultats<ResultatPossession>> ListerPossessionsPartageesAsync(Guid proprietaireId, string? recherche, FiltrePossessions? filtre, int saut, int prendre);

    /// <summary>
    /// Retourne le nom de l'ami s'il y a amitié entre les deux personnes et qu'il montre sa collection à ses amis; sinon rien.
    /// </summary>
    Task<string?> TrouverNomAmiPartageantAsync(Guid utilisateurId, Guid amiId);

    Task<PageDeResultats<ResultatRechercheJeu>> RechercherJeuxAsync(Guid utilisateurId, string texte, int saut, int prendre);

    /// <summary>
    /// Retourne les jeux visibles par la personne dont le nom entier ressemble à <paramref name="nom"/> (similarité de trigrammes),
    /// du plus semblable au moins semblable, limités à <paramref name="limite"/> résultats.
    /// </summary>
    Task<IReadOnlyList<ResultatRechercheJeu>> DetecterDoublonsAsync(Guid utilisateurId, string nom, int limite);

    Task<Possession?> ModifierPossessionAsync(Guid utilisateurId, Guid possessionId, short? note, string? commentaire, int partiesJouees);

    Task<bool> RetirerPossessionAsync(Guid utilisateurId, Guid possessionId);

    Task<Jeu?> TrouverJeuVisibleAsync(Guid utilisateurId, Guid jeuId);

    Task<ResultatAjoutPossession> AjouterPossessionAsync(Possession possession);

    /// <summary>
    /// Enregistre en une seule fois le jeu, ses mécaniques et la possession de son créateur.
    /// Les propriétés <see cref="Possession.Jeu"/> et de navigation doivent rester vides.
    /// </summary>
    Task<ResultatCreationJeu> CreerJeuAsync(Jeu jeu, IReadOnlyList<Guid> mecaniqueIds, Possession possession);
}

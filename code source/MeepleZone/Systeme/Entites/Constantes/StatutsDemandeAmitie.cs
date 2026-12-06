namespace MeepleZone.Systeme.Entites.Constantes;

public static class StatutsDemandeAmitie
{
    public const string EnAttente = "en_attente";

    public const string Ignoree = "ignoree";

    public const string Rejetee = "rejetee";

    /// <summary>
    /// Annulée ou retirée de sa liste par la personne qui demande. La ligne reste le temps de compter dans la limite
    /// quotidienne, mais n'apparaît plus nulle part.
    /// </summary>
    public const string Annulee = "annulee";
}

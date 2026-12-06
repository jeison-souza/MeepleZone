namespace MeepleZone.Domaines.Amitie;

public sealed class ParametresAmitie
{
    /// <summary>
    /// Nombre de demandes envoyées qu'une personne peut avoir à la fois, quel que soit leur état.
    /// </summary>
    public int LimiteDemandesEnvoyees { get; init; } = 5;

    /// <summary>
    /// Nombre de demandes d'une personne en 24 heures, annulées comprises. Au-delà, une demande par courriel est
    /// refusée et aucun courriel n'accompagne une demande par code.
    /// </summary>
    public int LimiteDemandesParJour { get; init; } = 5;

    /// <summary>
    /// Nombre de demandes visant une même adresse en 24 heures, tous comptes confondus, au-delà duquel plus aucun
    /// courriel ne lui est envoyé. La demande est tout de même créée.
    /// </summary>
    public int LimiteCourrielsParAdresse { get; init; } = 3;
}

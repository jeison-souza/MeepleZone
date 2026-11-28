namespace MeepleZone.Domaines.Amitie;

public sealed class ParametresAmitie
{
    /// <summary>
    /// Nombre de demandes envoyées qu'une personne peut avoir à la fois, quel que soit leur état.
    /// </summary>
    public int LimiteDemandesEnvoyees { get; init; } = 5;
}

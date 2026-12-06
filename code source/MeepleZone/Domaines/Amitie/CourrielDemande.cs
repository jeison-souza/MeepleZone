namespace MeepleZone.Domaines.Amitie;

/// <summary>Courriel qui accompagne une demande d'amitié, si elle est créée : un avis ou une invitation.</summary>
public sealed class CourrielDemande(string adresse, string nomDemandeur, bool invitation)
{
    public string Adresse { get; } = adresse;

    public string NomDemandeur { get; } = nomDemandeur;

    public bool Invitation { get; } = invitation;
}

namespace MeepleZone.Domaines.Amitie.Contrats.Enums;

public enum StatutEnvoiDemande
{
    Envoyee,
    Acceptee,
    DejaAmis,
    DemandeASoiMeme,
    CodeIntrouvable,
    SaisieInvalide,
    LimiteAtteinte,

    /// <summary>Trop de demandes par courriel en 24 heures. Une demande par code reste possible.</summary>
    LimiteCourrielAtteinte,
}

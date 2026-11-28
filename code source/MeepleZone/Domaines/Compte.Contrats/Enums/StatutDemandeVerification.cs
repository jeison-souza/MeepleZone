namespace MeepleZone.Domaines.Compte.Contrats.Enums;

public enum StatutDemandeVerification
{
    Envoyee,
    AucunCourriel,
    DejaVerifie,

    /// <summary>Un autre compte a déjà vérifié ce courriel.</summary>
    CourrielDejaUtilise,

    /// <summary>L'intervalle minimal depuis la demande précédente n'est pas écoulé.</summary>
    TropTot,

    /// <summary>La limite de demandes du compte, ou vers cette adresse, est atteinte.</summary>
    LimiteAtteinte,

    /// <summary>Le courriel n'a pas pu être envoyé. La demande compte tout de même dans les limites.</summary>
    EnvoiImpossible,

    CompteIntrouvable,
}

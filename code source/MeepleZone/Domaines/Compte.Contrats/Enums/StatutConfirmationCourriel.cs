namespace MeepleZone.Domaines.Compte.Contrats.Enums;

public enum StatutConfirmationCourriel
{
    /// <summary>Le courriel du compte est vérifié, par cette confirmation ou une précédente.</summary>
    Verifie,

    /// <summary>La demande n'existe pas, appartient à un autre compte ou porte sur un courriel que le compte n'a plus.</summary>
    LienInvalide,

    LienExpire,

    /// <summary>Un autre compte a déjà vérifié ce courriel.</summary>
    CourrielDejaUtilise,

    CompteIntrouvable,
}

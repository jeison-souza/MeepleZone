namespace MeepleZone.Systeme.Courriel;

public enum ModeEnvoiCourriel
{
    /// <summary>Le courriel part par Resend.</summary>
    Resend,

    /// <summary>En développement : le courriel est écrit dans le journal.</summary>
    Journal,

    /// <summary>Aucun envoi possible.</summary>
    Indisponible,
}

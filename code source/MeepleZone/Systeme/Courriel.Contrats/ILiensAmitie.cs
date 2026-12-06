namespace MeepleZone.Systeme.Courriel.Contrats;

/// <summary>Adresses du site placées dans les courriels des amitiés. Elles ne contiennent aucune donnée.</summary>
public interface ILiensAmitie
{
    /// <summary>Page des amis, où se trouvent les demandes reçues.</summary>
    string Amis();

    /// <summary>Page du profil, où le courriel se vérifie.</summary>
    string Profil();
}

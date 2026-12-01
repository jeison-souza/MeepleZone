namespace MeepleZone.Site.Authentification.PhotoConnexion;

/// <summary>Issue d'une demande de photo à un fournisseur, transmise au profil par le paramètre d'adresse « photo ».</summary>
public enum ResultatPhotoConnexion
{
    Prete,
    Aucune,
    AutreCompte,
    Echec,
}

public static class ResultatPhotoConnexionExtensions
{
    public const string Parametre = "photo";

    /// <summary>Valeur du paramètre d'adresse pour cette issue.</summary>
    public static string Valeur(this ResultatPhotoConnexion resultat)
    {
        return resultat switch
        {
            ResultatPhotoConnexion.Prete => "prete",
            ResultatPhotoConnexion.Aucune => "aucune",
            ResultatPhotoConnexion.AutreCompte => "autre-compte",
            _ => "echec",
        };
    }

    /// <summary>Issue correspondant à la valeur du paramètre, ou <c>null</c> si absente ou inconnue.</summary>
    public static ResultatPhotoConnexion? Lire(string? valeur)
    {
        return valeur switch
        {
            "prete" => ResultatPhotoConnexion.Prete,
            "aucune" => ResultatPhotoConnexion.Aucune,
            "autre-compte" => ResultatPhotoConnexion.AutreCompte,
            "echec" => ResultatPhotoConnexion.Echec,
            _ => null,
        };
    }

    /// <summary>Message affiché au profil. Aucun quand la photo est prête : la fenêtre de recadrage s'ouvre.</summary>
    public static string? Message(this ResultatPhotoConnexion resultat, string fournisseur)
    {
        return resultat switch
        {
            ResultatPhotoConnexion.Prete => null,
            ResultatPhotoConnexion.Aucune => $"Ce compte {fournisseur} n'a pas de photo utilisable.",
            ResultatPhotoConnexion.AutreCompte => $"Le compte {fournisseur} choisi n'est pas celui de cette connexion. Réessayez en choisissant le bon compte.",
            _ => $"La photo du compte {fournisseur} n'a pas pu être obtenue. Réessayez dans un instant.",
        };
    }
}

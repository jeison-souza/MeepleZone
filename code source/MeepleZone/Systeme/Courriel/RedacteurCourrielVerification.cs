using MeepleZone.Systeme.Courriel.Contrats;
using MeepleZone.Systeme.Courriel.Contrats.Modeles;
using System;

namespace MeepleZone.Systeme.Courriel;

/// <summary>
/// Courriel de vérification, rédigé à partir des gabarits du dossier <c>Modeles</c>. Les valeurs placées dans la
/// version HTML sont encodées.
/// </summary>
public class RedacteurCourrielVerification : IRedacteurCourrielVerification
{
    private const string Sujet = "Vérification de votre courriel MeepleZone";

    public MessageCourriel Rediger(string destinataire, string lien, TimeSpan dureeValidite)
    {
        var duree = DecrireDuree(dureeValidite);

        var texte = Remplir(Gabarits.LireTexte("verification-courriel.txt"), lien, duree);
        var contenu = Remplir(Gabarits.LireTexte("verification-courriel.html"), Gabarits.Encoder(lien), Gabarits.Encoder(duree));

        return Gabarits.Composer(destinataire, Sujet, texte, contenu);
    }

    private static string Remplir(string modele, string lien, string duree)
    {
        return modele
            .Replace("{{Lien}}", lien, StringComparison.Ordinal)
            .Replace("{{Duree}}", duree, StringComparison.Ordinal);
    }

    private static string DecrireDuree(TimeSpan duree)
    {
        // Une durée de moins d'une minute est annoncée comme une minute, jamais comme zéro.
        var minutes = Math.Max(1, (int)duree.TotalMinutes);
        var (nombre, unite) = minutes % 60 == 0 ? (minutes / 60, "heure") : (minutes, "minute");

        return nombre > 1 ? $"{nombre} {unite}s" : $"{nombre} {unite}";
    }
}

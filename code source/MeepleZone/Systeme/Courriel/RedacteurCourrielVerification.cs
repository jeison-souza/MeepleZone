using MeepleZone.Systeme.Courriel.Contrats;
using MeepleZone.Systeme.Courriel.Contrats.Modeles;
using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Encodings.Web;
using System.Text.Unicode;

namespace MeepleZone.Systeme.Courriel;

/// <summary>
/// Courriel de vérification, rédigé à partir des gabarits du dossier <c>Modeles</c>. Les valeurs placées dans la
/// version HTML sont encodées.
/// </summary>
public class RedacteurCourrielVerification : IRedacteurCourrielVerification
{
    private const string Sujet = "Vérification de votre courriel MeepleZone";
    private const string IdentifiantLogo = "logo";
    private const string FichierLogo = "logo.png";

    // Les lettres accentuées restent lisibles; les caractères propres au HTML sont toujours encodés.
    private static readonly HtmlEncoder Encodeur = HtmlEncoder.Create(UnicodeRanges.BasicLatin, UnicodeRanges.Latin1Supplement);

    public MessageCourriel Rediger(string destinataire, string lien, TimeSpan dureeValidite)
    {
        var duree = DecrireDuree(dureeValidite);

        var texte = Remplir(LireTexte("verification-courriel.txt"), lien, duree);
        var contenu = Remplir(LireTexte("verification-courriel.html"), Encodeur.Encode(lien), Encodeur.Encode(duree));
        var html = LireTexte("gabarit.html").Replace("{{Contenu}}", contenu, StringComparison.Ordinal);

        return new MessageCourriel(destinataire, Sujet, texte, html) { Images = LireImages(html) };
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

    private static IReadOnlyList<ImageCourriel> LireImages(string html)
    {
        if (!html.Contains($"cid:{IdentifiantLogo}", StringComparison.Ordinal))
        {
            return [];
        }

        using var flux = Ouvrir(FichierLogo);
        using var memoire = new MemoryStream();
        flux.CopyTo(memoire);

        return [new ImageCourriel(IdentifiantLogo, FichierLogo, "image/png", memoire.ToArray())];
    }

    private static string LireTexte(string fichier)
    {
        using var lecteur = new StreamReader(Ouvrir(fichier));

        // Les fins de ligne ne dépendent pas du poste qui a compilé.
        return lecteur.ReadToEnd().ReplaceLineEndings("\n");
    }

    private static Stream Ouvrir(string fichier)
    {
        return typeof(RedacteurCourrielVerification).Assembly.GetManifestResourceStream($"Modeles/{fichier}")
            ?? throw new InvalidOperationException($"Gabarit de courriel absent : {fichier}.");
    }
}

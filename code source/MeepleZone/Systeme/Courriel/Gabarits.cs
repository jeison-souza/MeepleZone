using MeepleZone.Systeme.Courriel.Contrats.Modeles;
using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Encodings.Web;
using System.Text.Unicode;

namespace MeepleZone.Systeme.Courriel;

/// <summary>Lecture des gabarits et des images du dossier <c>Modeles</c>, communs aux courriels.</summary>
internal static class Gabarits
{
    private const string IdentifiantLogo = "logo";
    private const string FichierLogo = "logo.png";

    // Les lettres accentuées restent lisibles; les caractères propres au HTML sont toujours encodés.
    private static readonly HtmlEncoder Encodeur = HtmlEncoder.Create(UnicodeRanges.BasicLatin, UnicodeRanges.Latin1Supplement);

    public static string Encoder(string valeur)
    {
        return Encodeur.Encode(valeur);
    }

    /// <summary>
    /// Assemble le message : le contenu HTML est placé dans le gabarit commun et les images qu'il désigne sont jointes.
    /// </summary>
    public static MessageCourriel Composer(string destinataire, string sujet, string texte, string contenu)
    {
        var html = LireTexte("gabarit.html").Replace("{{Contenu}}", contenu, StringComparison.Ordinal);

        return new MessageCourriel(destinataire, sujet, texte, html) { Images = LireImages(html) };
    }

    public static string LireTexte(string fichier)
    {
        using var lecteur = new StreamReader(Ouvrir(fichier));

        // Les fins de ligne ne dépendent pas du poste qui a compilé.
        return lecteur.ReadToEnd().ReplaceLineEndings("\n");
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

    private static Stream Ouvrir(string fichier)
    {
        return typeof(Gabarits).Assembly.GetManifestResourceStream($"Modeles/{fichier}")
            ?? throw new InvalidOperationException($"Gabarit de courriel absent : {fichier}.");
    }
}

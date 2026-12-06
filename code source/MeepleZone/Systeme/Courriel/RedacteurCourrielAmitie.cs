using MeepleZone.Systeme.Courriel.Contrats;
using MeepleZone.Systeme.Courriel.Contrats.Modeles;
using System;

namespace MeepleZone.Systeme.Courriel;

/// <summary>
/// Courriels des demandes d'amitié : l'avis et l'invitation. Le nom de la personne qui fait la demande vient d'elle :
/// il est ramené sur une ligne, encodé dans la version HTML et absent de l'objet du message.
/// </summary>
public class RedacteurCourrielAmitie : IRedacteurCourrielAmitie
{
    private const string SujetAvis = "Nouvelle demande d'amitié sur MeepleZone";
    private const string SujetInvitation = "Invitation à rejoindre MeepleZone";

    // Séparateurs de ligne et de paragraphe d'Unicode, que char.IsControl ne couvre pas.
    private const char SeparateurLigne = (char)0x2028;
    private const char SeparateurParagraphe = (char)0x2029;

    public MessageCourriel RedigerAvis(string destinataire, string nomDemandeur, string lien)
    {
        return Rediger("demande-amitie", SujetAvis, destinataire, nomDemandeur, lien);
    }

    public MessageCourriel RedigerInvitation(string destinataire, string nomDemandeur, string lien)
    {
        return Rediger("invitation-amitie", SujetInvitation, destinataire, nomDemandeur, lien);
    }

    private static MessageCourriel Rediger(string modele, string sujet, string destinataire, string nomDemandeur, string lien)
    {
        var nom = RamenerSurUneLigne(nomDemandeur);

        var texte = Remplir(Gabarits.LireTexte($"{modele}.txt"), lien, nom);
        var contenu = Remplir(Gabarits.LireTexte($"{modele}.html"), Gabarits.Encoder(lien), Gabarits.Encoder(nom));

        return Gabarits.Composer(destinataire, sujet, texte, contenu);
    }

    private static string Remplir(string modele, string lien, string nom)
    {
        // Le nom est placé en dernier : un marqueur écrit dans un nom reste tel quel.
        return modele
            .Replace("{{Lien}}", lien, StringComparison.Ordinal)
            .Replace("{{Demandeur}}", nom, StringComparison.Ordinal);
    }

    private static string RamenerSurUneLigne(string nom)
    {
        var caracteres = nom.ToCharArray();
        for (var i = 0; i < caracteres.Length; i++)
        {
            if (char.IsControl(caracteres[i]) || caracteres[i] is SeparateurLigne or SeparateurParagraphe)
            {
                caracteres[i] = ' ';
            }
        }

        return new string(caracteres).Trim();
    }
}

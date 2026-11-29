namespace MeepleZone.Systeme.Interfaces;

/// <summary>Image jointe à un courriel. <paramref name="Identifiant"/> est celui que le HTML désigne par <c>cid:</c>.</summary>
public record ImageCourriel(string Identifiant, string NomFichier, string TypeContenu, byte[] Contenu);

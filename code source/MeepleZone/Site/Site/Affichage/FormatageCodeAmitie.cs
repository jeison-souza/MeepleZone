namespace MeepleZone.Site.Affichage;

/// <summary>Affichage du code d'amitié : enregistré sans trait d'union, présenté en deux groupes de quatre.</summary>
public static class FormatageCodeAmitie
{
    private const int LongueurCode = 8;

    private const int LongueurGroupe = 4;

    /// <summary>Un code d'une longueur inattendue est rendu tel quel.</summary>
    public static string EnGroupes(string code)
    {
        if (code.Length != LongueurCode)
        {
            return code;
        }

        return $"{code[..LongueurGroupe]}-{code[LongueurGroupe..]}";
    }
}

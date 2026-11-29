using System;

namespace MeepleZone.Systeme.Interfaces;

public interface IRedacteurCourrielVerification
{
    /// <summary>
    /// Rédige le courriel qui porte le lien de vérification et annonce sa durée de validité.
    /// </summary>
    MessageCourriel Rediger(string destinataire, string lien, TimeSpan dureeValidite);
}

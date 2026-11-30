using System;

namespace MeepleZone.Site.Photos;

/// <summary>Prévient les composants affichés quand la personne connectée change ou retire sa photo.</summary>
public sealed class SuiviPhotoProfil
{
    public event Action<Guid?>? PhotoModifiee;

    public void Signaler(Guid? photoId) => PhotoModifiee?.Invoke(photoId);
}

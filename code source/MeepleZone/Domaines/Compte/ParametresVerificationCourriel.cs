using System;

namespace MeepleZone.Domaines.Compte;

/// <summary>
/// Valeurs de l'ADR 0017. Les limites par compte et par adresse portent sur <see cref="Fenetre"/>.
/// </summary>
public sealed class ParametresVerificationCourriel
{
    public static readonly TimeSpan Fenetre = TimeSpan.FromHours(24);

    public TimeSpan DureeValidite { get; init; } = TimeSpan.FromHours(24);

    public TimeSpan IntervalleMinimal { get; init; } = TimeSpan.FromMinutes(1);

    public int MaximumParCompte { get; init; } = 5;

    public int MaximumParAdresse { get; init; } = 3;
}

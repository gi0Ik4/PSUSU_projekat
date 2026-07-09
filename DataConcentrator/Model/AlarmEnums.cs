namespace DataConcentrator
{
    /// <summary>Da li alarm reaguje kada vrednost predje IZNAD ili ISPOD granice.</summary>
    public enum AlarmDirection
    {
        Above,
        Below
    }

    /// <summary>Stanje alarma: Inactive (nema alarma), Active (alarm aktivan, nije potvrdjen),
    /// Acknowledged (alarm potvrdjen od strane korisnika, uslov jos uvek traje).</summary>
    public enum AlarmState
    {
        Inactive,
        Active,
        Acknowledged
    }
}

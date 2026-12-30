namespace Accordeon_Project.App;

/// <summary>
/// Cycle de vie du micro partagé par les vues d'entraînement : création à la demande
/// avec l'appareil choisi dans les réglages, oubli quand l'appareil change, libération finale.
/// La gestion des boucles d'écoute (générations, annulation) reste dans les vues.
/// </summary>
interface IMicService
{
    /// <summary>Rend le micro en cours, créé au premier appel avec l'identifiant de réglage courant.</summary>
    Microphone GetOrStart();

    /// <summary>Oublie le micro : le prochain appel utilisera les nouveaux réglages.</summary>
    Task ResetAsync();

    /// <summary>Libère le micro (fermeture de l'application).</summary>
    void Release();
}
using System.Globalization;

namespace AssetFlow.Application.Notifications;

/// <summary>Messages en français des notifications. Les dates suivent le format jj/mm/aaaa.</summary>
public static class NotificationMessages
{
    private const int MaxLength = 300;

    public static string LoanStarted(string code, string name, DateOnly? dueOn) =>
        dueOn is { } due
            ? Build($"Le matériel {code} ({name}) vous a été prêté. Échéance : {Format(due)}.")
            : Build($"Le matériel {code} ({name}) vous a été prêté, sans échéance.");

    public static string LoanOverdueForBorrower(string code, string name, DateOnly dueOn) =>
        Build($"Le matériel {code} ({name}) est en retard : l'échéance était le {Format(dueOn)}. Merci de le restituer.");

    public static string LoanOverdueForManager(string borrowerName, string code, string name, DateOnly dueOn) =>
        Build($"{borrowerName} n'a pas restitué {code} ({name}) : échéance dépassée depuis le {Format(dueOn)}.");

    public static string ReservationCreated(string code, string name, DateOnly from, DateOnly to) =>
        Build($"Une réservation vous a été créée pour {code} ({name}) du {Format(from)} au {Format(to)}.");

    public static string ReservationCancelled(string code, string name, DateOnly from, DateOnly to) =>
        Build($"La réservation de {code} ({name}) du {Format(from)} au {Format(to)} a été annulée.");

    public static string ReservationStarting(string code, string name, DateOnly to) =>
        Build($"Votre réservation de {code} ({name}) commence aujourd'hui et se termine le {Format(to)}.");

    private static string Format(DateOnly date) => date.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture);

    /// <summary>Tronque sans jamais dépasser la limite de la colonne, même avec des noms très longs.</summary>
    private static string Build(string message) =>
        message.Length <= MaxLength ? message : string.Concat(message.AsSpan(0, MaxLength - 1), "…");
}

import { useEffect, useState } from 'react';
import { Link } from 'react-router';
import { notificationApi } from './notificationApi';
import { UNREAD_POLL_INTERVAL_MS } from './notificationLabels';

/** Lien vers le centre de notifications, avec le nombre de notifications non lues. */
export function NotificationBell() {
  const unread = useUnreadCount();
  const label = unread > 0 ? `Notifications, ${unread} non lue(s)` : 'Notifications';

  return (
    <Link
      to="/notifications"
      aria-label={label}
      className="relative inline-flex h-9 w-9 items-center justify-center rounded-md text-slate-600 hover:bg-slate-100 hover:text-slate-900"
    >
      <svg
        aria-hidden="true"
        viewBox="0 0 24 24"
        className="h-5 w-5"
        fill="none"
        stroke="currentColor"
        strokeWidth={2}
      >
        <path
          strokeLinecap="round"
          strokeLinejoin="round"
          d="M15 17h5l-1.4-1.4A2 2 0 0 1 18 14.2V11a6 6 0 0 0-5-5.9V4a1 1 0 0 0-2 0v1.1A6 6 0 0 0 6 11v3.2a2 2 0 0 1-.6 1.4L4 17h5m6 0a3 3 0 0 1-6 0"
        />
      </svg>
      {unread > 0 && (
        <span
          aria-hidden="true"
          className="absolute -right-0.5 -top-0.5 min-w-[1.25rem] rounded-full bg-rose-600 px-1 text-center text-xs font-semibold text-white"
        >
          {unread > 99 ? '99+' : unread}
        </span>
      )}
    </Link>
  );
}

/** Interroge le compteur à intervalle régulier. Une erreur réseau ne doit pas casser la navigation : la cloche reste muette. */
function useUnreadCount(): number {
  const [count, setCount] = useState(0);

  useEffect(() => {
    let active = true;

    const refresh = () => {
      notificationApi.unreadCount().then(
        (result) => {
          if (active) {
            setCount(result.count);
          }
        },
        () => {
          // Indicateur uniquement : on garde la dernière valeur connue.
        },
      );
    };

    refresh();
    const timer = window.setInterval(refresh, UNREAD_POLL_INTERVAL_MS);

    return () => {
      active = false;
      window.clearInterval(timer);
    };
  }, []);

  return count;
}

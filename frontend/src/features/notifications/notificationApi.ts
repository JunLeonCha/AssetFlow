import { apiFetch } from '../../shared/api/client';
import { buildQuery } from '../../shared/api/query';
import type { Notification, Page } from '../../shared/api/types';

export const notificationApi = {
  list: (query: { unread: boolean; page: number; pageSize: number }, signal?: AbortSignal) =>
    apiFetch<Page<Notification>>(
      `/me/notifications${buildQuery({ unread: query.unread ? 'true' : undefined, page: query.page, pageSize: query.pageSize })}`,
      { signal },
    ),

  unreadCount: (signal?: AbortSignal) =>
    apiFetch<{ count: number }>('/me/notifications/unread-count', { signal }),

  markRead: (notificationId: string) =>
    apiFetch<void>(`/me/notifications/${notificationId}/read`, { method: 'POST' }),

  markAllRead: () => apiFetch<void>('/me/notifications/read-all', { method: 'POST' }),
};

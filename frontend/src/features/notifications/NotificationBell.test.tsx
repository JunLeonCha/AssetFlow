import { screen } from '@testing-library/react';
import { afterEach, describe, expect, it, vi } from 'vitest';
import { anonymousAuth, jsonResponse, renderInApp } from '../../test/render';
import { NotificationBell } from './NotificationBell';

describe('NotificationBell', () => {
  afterEach(() => {
    vi.restoreAllMocks();
  });

  it('affiche le nombre de notifications non lues', async () => {
    vi.spyOn(globalThis, 'fetch').mockResolvedValue(jsonResponse({ count: 3 }));

    renderInApp(<NotificationBell />, {
      route: '/',
      path: '/',
      auth: anonymousAuth({ status: 'authenticated' }),
    });

    expect(await screen.findByRole('link', { name: 'Notifications, 3 non lue(s)' })).toHaveAttribute(
      'href',
      '/notifications',
    );
    expect(screen.getByText('3')).toBeInTheDocument();
  });

  it('reste sobre quand il n’y a rien à lire', async () => {
    vi.spyOn(globalThis, 'fetch').mockResolvedValue(jsonResponse({ count: 0 }));

    renderInApp(<NotificationBell />, {
      route: '/',
      path: '/',
      auth: anonymousAuth({ status: 'authenticated' }),
    });

    expect(await screen.findByRole('link', { name: 'Notifications' })).toBeInTheDocument();
    expect(screen.queryByText('0')).not.toBeInTheDocument();
  });
});

import { render, screen } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { describe, expect, it, vi } from 'vitest';
import { ConfirmDialog } from './ConfirmDialog';

const baseProps = {
  title: 'Archiver cet actif ?',
  description: 'Un actif archivé ne peut plus être prêté.',
  confirmLabel: 'Archiver',
};

describe('ConfirmDialog', () => {
  it('se présente comme une boîte modale et place le focus sur Annuler', () => {
    render(<ConfirmDialog {...baseProps} open onConfirm={vi.fn()} onCancel={vi.fn()} />);

    const dialog = screen.getByRole('alertdialog', { name: 'Archiver cet actif ?' });
    expect(dialog).toHaveAttribute('aria-modal', 'true');
    expect(screen.getByRole('button', { name: 'Annuler' })).toHaveFocus();
  });

  it('ferme avec la touche Échap', async () => {
    const onCancel = vi.fn();
    render(<ConfirmDialog {...baseProps} open onConfirm={vi.fn()} onCancel={onCancel} />);

    await userEvent.keyboard('{Escape}');

    expect(onCancel).toHaveBeenCalledTimes(1);
  });

  it('appelle onConfirm au clic sur le bouton de confirmation', async () => {
    const onConfirm = vi.fn();
    render(<ConfirmDialog {...baseProps} open onConfirm={onConfirm} onCancel={vi.fn()} />);

    await userEvent.click(screen.getByRole('button', { name: 'Archiver' }));

    expect(onConfirm).toHaveBeenCalledTimes(1);
  });

  it('ne se ferme pas pendant une opération en cours', async () => {
    const onCancel = vi.fn();
    render(<ConfirmDialog {...baseProps} open busy onConfirm={vi.fn()} onCancel={onCancel} />);

    await userEvent.keyboard('{Escape}');

    expect(onCancel).not.toHaveBeenCalled();
    expect(screen.getByRole('button', { name: 'Annuler' })).toBeDisabled();
  });

  it('ne rend rien tant qu’elle est fermée', () => {
    render(<ConfirmDialog {...baseProps} open={false} onConfirm={vi.fn()} onCancel={vi.fn()} />);

    expect(screen.queryByRole('alertdialog')).not.toBeInTheDocument();
  });
});

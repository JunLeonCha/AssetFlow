import { expect, test, type Page } from '@playwright/test';

// Comptes synthétiques créés par `--seed-demo` (DEMO_SEED=true). Ils n'existent qu'en démonstration locale.
const ADMIN = { email: 'admin@demo.assetflow.test', password: 'Demo-AssetFlow-2026' };
const MANAGER = { email: 'gestion@demo.assetflow.test', password: 'Demo-AssetFlow-2026' };
const COLLABORATOR = { email: 'alice@demo.assetflow.test', password: 'Demo-AssetFlow-2026' };

async function signIn(page: Page, account: { email: string; password: string }) {
  await page.goto('/connexion');
  await page.getByLabel(/Adresse e-mail/).fill(account.email);
  await page.getByLabel(/Mot de passe/).fill(account.password);
  await page.getByRole('button', { name: 'Se connecter' }).click();
  // Attendre la session établie (navigation visible) avant de charger une autre page.
  await expect(page.getByRole('navigation', { name: 'Navigation principale' })).toBeVisible();
}

function isoDaysFromToday(days: number): string {
  const date = new Date();
  date.setDate(date.getDate() + days);
  return date.toISOString().slice(0, 10);
}

test('parcours central : créer un actif, le prêter, puis enregistrer son retour', async ({ page }) => {
  await signIn(page, MANAGER);
  await expect(page.getByRole('heading', { name: 'Inventaire' })).toBeVisible();

  const suffix = Date.now().toString(36).toUpperCase();
  const name = `Caméra e2e ${suffix}`;

  await page.getByRole('link', { name: 'Nouvel actif' }).click();
  await page.getByLabel(/Code d'inventaire/).fill(`E2E-${suffix}`);
  await page.getByLabel(/^Nom/).fill(name);
  await page.getByRole('button', { name: "Créer l'actif" }).click();
  await expect(page.getByRole('heading', { name })).toBeVisible();

  await page.getByRole('link', { name: 'Prêter' }).click();
  await page.getByLabel(/Emprunteur/).selectOption({ label: 'Alice Martin (alice@demo.assetflow.test)' });
  await page.getByRole('button', { name: 'Enregistrer le prêt' }).click();
  await expect(page.getByText('Prêt enregistré.')).toBeVisible();
  await expect(page.getByText(/Emprunté par Alice Martin/)).toBeVisible();

  await page.getByRole('button', { name: 'Enregistrer le retour' }).first().click();
  await page.getByRole('alertdialog').getByRole('button', { name: 'Enregistrer le retour' }).click();
  await expect(page.getByText(/Retour enregistré/)).toBeVisible();
  // Un actif rendu redevient prêtable : le bouton « Prêter » réapparaît.
  await expect(page.getByRole('link', { name: 'Prêter' })).toBeVisible();
});

test('les retards du jeu de démonstration sont visibles dans le suivi des prêts', async ({ page }) => {
  await signIn(page, MANAGER);

  await page.goto('/prets?statut=OVERDUE');

  await expect(page.getByRole('table', { name: 'Liste des emprunts' })).toContainText('CAM-0001');
  await expect(page.getByRole('table', { name: 'Liste des emprunts' })).toContainText('En retard');
});

test("l'administrateur voit les collaborateurs et leurs rôles", async ({ page }) => {
  await signIn(page, ADMIN);

  await page.getByRole('link', { name: 'Collaborateurs' }).click();

  await expect(page.getByRole('heading', { name: 'Collaborateurs' })).toBeVisible();
  await expect(page.getByRole('table')).toContainText('Alice Martin');
  await expect(page.getByRole('table')).toContainText('Mathieu Gestion');
});

test('un collaborateur ne voit que ses propres emprunts et pas le catalogue', async ({ page }) => {
  await signIn(page, COLLABORATOR);
  await expect(page.getByRole('heading', { name: 'Mes emprunts' })).toBeVisible();

  await expect(page.getByRole('table', { name: 'Liste des emprunts' })).toContainText('PC-0001');
  await expect(page.getByRole('table', { name: 'Liste des emprunts' })).not.toContainText('CAM-0001');
  await expect(page.getByRole('link', { name: 'Inventaire' })).toHaveCount(0);
});

test('réservation : le gestionnaire réserve, le collaborateur est notifié et voit sa réservation', async ({
  page,
}) => {
  await signIn(page, MANAGER);

  const suffix = Date.now().toString(36).toUpperCase();
  const code = `RES-${suffix}`;
  const name = `Tablette e2e ${suffix}`;

  await page.getByRole('link', { name: 'Nouvel actif' }).click();
  await page.getByLabel(/Code d'inventaire/).fill(code);
  await page.getByLabel(/^Nom/).fill(name);
  await page.getByRole('button', { name: "Créer l'actif" }).click();
  await expect(page.getByRole('heading', { name })).toBeVisible();

  // Étiquette imprimable : le QR code est servi par l'API et affiché sur la page.
  await page.getByRole('link', { name: 'Étiquette' }).click();
  await expect(page.getByRole('img', { name: `QR code de l'actif ${code}` })).toBeVisible();

  await page.goto('/reservations');
  await page.getByLabel(/^Actif/).selectOption({ label: `${code} — ${name}` });
  await page.getByLabel(/^Collaborateur/).selectOption({ label: 'Alice Martin (alice@demo.assetflow.test)' });
  await page.getByLabel(/^Du/).fill(isoDaysFromToday(30));
  await page.getByLabel(/^Au/).fill(isoDaysFromToday(32));
  await page.getByRole('button', { name: 'Réserver' }).click();

  await expect(page.getByText(`Réservation de ${code} créée pour Alice Martin.`)).toBeVisible();
  await expect(page.getByRole('table', { name: 'Liste des réservations' })).toContainText(code);

  // Le collaborateur reçoit une notification et retrouve la réservation dans ses emprunts.
  await page.getByRole('button', { name: 'Se déconnecter' }).click();
  await signIn(page, COLLABORATOR);
  await expect(page.getByRole('link', { name: /Notifications, \d+ non lue/ })).toBeVisible();

  await page.goto('/notifications');
  await expect(page.getByText(code, { exact: false }).first()).toBeVisible();

  await page.goto('/mes-emprunts');
  await expect(page.getByRole('table', { name: 'Mes réservations à venir' })).toContainText(code);
});

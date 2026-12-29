# AssetFlow

> **Gestion de prêts de matériel** — projet portfolio : spécifications, puis implémentation du MVP (M1 à M3) et de la V2 (réservations, étiquettes QR, notifications).

## Pourquoi ce SaaS ?

Les petites structures ne savent plus qui utilise quel matériel, ni quand il doit être restitué.

**Proposition de valeur :** enregistrer les matériels identifiés individuellement, les affecter à des personnes et conserver l’historique des prêts.

## Stack

| Couche | Choix |
|---|---|
| Frontend | React 19 + Vite + TypeScript (strict) + Tailwind CSS 4 + React Router |
| Backend | **C#** — ASP.NET Core 10 (Web API) + EF Core 10 + Npgsql |
| Base de données | PostgreSQL 17 (contraintes, index partiels, verrous `FOR UPDATE`) |
| Conteneurs | Docker / Docker Compose (`db`, `migrate`, `api`, `frontend`) |
| Tests | xUnit, Testcontainers, Vitest + Testing Library, Playwright |

## Fonctionnalités du MVP (livrées)

- **Catalogue** d’actifs avec code d’inventaire unique par espace et numéro de série facultatif. États : disponible, prêté, archivé.
- **Prêt** à un collaborateur, avec échéance facultative. Un actif ne peut avoir qu’un prêt en cours, même sous requêtes simultanées.
- **Retour** en un clic (avec confirmation). L’historique reste consultable ; un actif rendu redevient prêtable.
- **Retards** calculés à la lecture et signalés dans la fiche, le catalogue et le suivi des prêts.
- **Recherche** par nom, catégorie, code d’inventaire ou détenteur actuel.
- **Rôles** collaborateur / gestionnaire / administrateur, vérifiés côté API.

## Fonctionnalités de la V2 (livrées)

- **Réservations** : le gestionnaire réserve un actif pour un collaborateur, sur une période à venir d’au plus 365 jours (aujourd’hui compris). Deux réservations actives d’un même actif ne se chevauchent jamais, même sous requêtes simultanées. Annuler une réservation conserve son historique. Un prêt peut honorer la réservation de son emprunteur ; un prêt ne peut pas empiéter sur une autre réservation.
- **Étiquettes QR** : page imprimable pour chaque actif (`/inventaire/:id/etiquette`), avec un QR code SVG qui renvoie vers la fiche de l’actif.
- **Notifications** : cloche avec le nombre de notifications non lues, centre `/notifications` et marquage comme lu. Elles signalent une réservation créée ou annulée, un prêt commencé, le début d’une réservation et les retards.

**Hors périmètre (MVP et V2) :** géolocalisation, scan RFID/QR mobile, amortissement et comptabilité, notifications par courriel ou push.

## Démo en trois étapes

1. **Créer un actif** — le gestionnaire ajoute un ordinateur avec un code d’inventaire unique à son espace.
2. **Prêter** — il sélectionne un collaborateur et une échéance ; l’actif devient indisponible pour un second prêt.
3. **Restituer** — il marque l’emprunt comme retourné ; l’actif est de nouveau prêtable et l’historique reste consultable.

## Démarrage rapide (Docker)

Prérequis : Docker avec Compose v2.

```bash
cp .env.example .env
# Remplacer chaque valeur « change-me » (ex. : openssl rand -base64 48 pour SESSION_SECRET)
docker compose up --build -d
docker compose ps
```

Ouvrir **http://localhost:5173** (ou la valeur de `FRONTEND_PORT`).

Avec `DEMO_SEED=true` (valeur par défaut dans `.env.example`), le jeu de données synthétique est inséré :

| Rôle | Adresse | Mot de passe |
|---|---|---|
| Administrateur | `admin@demo.assetflow.test` | `Demo-AssetFlow-2026` |
| Gestionnaire | `gestion@demo.assetflow.test` | `Demo-AssetFlow-2026` |
| Collaborateur | `alice@demo.assetflow.test` | `Demo-AssetFlow-2026` |

Ces comptes et ce mot de passe n’existent que dans la démonstration locale. Ne jamais activer `DEMO_SEED` en production.

### Variables d’environnement

| Variable | Rôle |
|---|---|
| `POSTGRES_DB`, `POSTGRES_USER`, `POSTGRES_PASSWORD` | Paramètres du conteneur PostgreSQL |
| `ConnectionStrings__Default` | Chaîne de connexion de l’API (même mot de passe, hôte `db`) |
| `SESSION_SECRET` | Secret HMAC des jetons de session, 32 caractères minimum. L’API refuse de démarrer en production avec « change-me » |
| `APP_ORIGIN` | Origine du frontend, pour la politique CORS |
| `FRONTEND_PORT` | Port publié sur l’hôte (5173 par défaut) |
| `DEMO_SEED` | `true` pour insérer le jeu de données de démonstration |

## Développement local

Prérequis : .NET SDK 10, Node.js 24 (version utilisée pour les tests) et une base PostgreSQL 17. Pour la base, un conteneur suffit :

```bash
docker run -d --name assetflow-dev-db -e POSTGRES_USER=app -e POSTGRES_PASSWORD=change-me \
  -e POSTGRES_DB=assetflow -p 127.0.0.1:5432:5432 postgres:17-alpine
```

**Backend** (API sur http://localhost:5080) :

```bash
cd backend
dotnet restore AssetFlow.slnx
dotnet run --project src/AssetFlow.Api -- --migrate --seed-demo   # migrations + démo, optionnel
ASPNETCORE_URLS=http://localhost:5080 dotnet run --project src/AssetFlow.Api
```

Les réglages de développement (chaîne de connexion locale, secret de test, cookie non sécurisé en HTTP) sont dans `appsettings.Development.json`. Le job de notifications (retards, réservations qui débutent) tourne toutes les 15 minutes dans l’API ; `Notifications__Enabled=false` le désactive. Documentation OpenAPI : http://localhost:5080/openapi/v1.json.

**Frontend** (Vite sur http://localhost:5173, `/api` relayé vers l’API) :

```bash
cd frontend
npm ci
npm run dev                  # ou : npm run dev -- --port 5174 si 5173 est déjà pris
```

Pour pointer le proxy vers une autre API : `VITE_API_PROXY_TARGET=http://localhost:xxxx npm run dev`.

## Tests

| Périmètre | Commande | Ce qui est vérifié |
|---|---|---|
| Domaine (xUnit) | `dotnet test backend/tests/AssetFlow.Domain.Tests` | Règles AS-01 à AS-07, réservations, notifications, value objects, politique de rôles |
| Application (xUnit + fakes) | `dotnet test backend/tests/AssetFlow.Application.Tests` | Cas d’usage (prêts, réservations, notifications), droits par rôle, isolation par espace |
| Intégration (PostgreSQL réel) | `dotnet test backend/tests/AssetFlow.Api.Tests` | Endpoints, concurrence (CA-01, CA-05), index partiel, contrainte d’exclusion des réservations, clés composites, CSRF, sessions, étiquettes QR |
| Frontend (Vitest) | `cd frontend && npm test` | Client HTTP, validations, états des écrans, double envoi, boîte de confirmation |
| End-to-end (Playwright) | `cd frontend && npx playwright install chromium && npm run e2e` | Parcours central, retard visible, droits par rôle, réservation avec notification et étiquette QR, sur la stack Compose avec `DEMO_SEED=true` (`E2E_BASE_URL` pour l’URL du frontend, par défaut `http://localhost:5173`) |

Les tests d’intégration démarrent un PostgreSQL éphémère avec Testcontainers (Docker requis). Sans Docker, définir `ASSETFLOW_TEST_CONNECTION_STRING` vers un serveur PostgreSQL qui autorise `CREATE DATABASE`.

Vérifications frontend : `npm run lint`, `npm run typecheck`, `npm run format:check`, `npm run build`.

## Architecture

```text
Navigateur (React)  ──HTTPS/JSON──▶  API ASP.NET Core  ──▶  PostgreSQL
                                      │
                                      ├─ API          endpoints, session, CSRF, erreurs
                                      ├─ Application  cas d’usage, ports, DTO
                                      ├─ Domain       agrégats, value objects, règles
                                      └─ Infrastructure  EF Core, Npgsql, PBKDF2, HMAC
```

Cinq contextes bornés : **Identité et accès** (espace, utilisateur, session), **Inventaire** (actif), **Prêts** (emprunt), **Réservations** (période réservée sur un actif) et **Notifications** (message adressé à un utilisateur). Les agrégats se référencent par identifiant.

### Où sont garanties les règles métier

| Règle | Garantie |
|---|---|
| AS-02 un seul prêt actif par actif | Verrou `SELECT … FOR UPDATE` sur l’actif, puis index unique partiel `one_open_loan_per_asset` |
| AS-03 archivage et prêt mutuellement exclusifs | Même verrou sur l’actif ; `ASSET_ON_LOAN` ou `ASSET_ARCHIVED` |
| AS-05 échéance ≥ début du prêt | Domaine + contrainte `CHECK` |
| AS-06 retard à la lecture | `Loan.IsOverdueAt(now)` ; aucune colonne stockée |
| AS-07 code unique par espace | Contrainte `UNIQUE (organization_id, inventory_code)` |
| Tenant à chaque niveau | Clés étrangères composites `(organization_id, …)` vers actifs et appartenances |
| RES-02 réservations actives sans chevauchement | Verrou `FOR UPDATE` sur l’actif, puis contrainte d’exclusion GiST `ex_reservations_asset_period` ; `RESERVATION_CONFLICT` |
| RES-05 et RES-06 prêt et réservation | `ReservationPolicy`, évaluée dans la transaction du prêt sous le même verrou ; la réservation honorée est référencée par `fulfilled_by_loan_id` |
| NOT-01 notification unique par événement | Clé `dedupe_key` unique, insertion `ON CONFLICT DO NOTHING` |

## Décisions et compromis

- **ASP.NET Core plutôt que Node pour l’API.** Un domaine typé, EF Core avec migrations versionnées et un runtime léger en conteneur. Compromis : l’équipe doit maîtriser .NET, et le frontend reste en TypeScript.
- **Garanties dans PostgreSQL, pas seulement dans le code.** Index partiel, `CHECK` et clés composites protègent les invariants même si une autre instance de l’API contourne la règle. Compromis : une partie du SQL est spécifique à PostgreSQL.
- **Sessions serveur opaques, pas de JWT.** Une session se révoque immédiatement (déconnexion, expiration) et son jeton n’est stocké qu’en HMAC. Compromis : une lecture en base par requête, peu coûteuse grâce à l’index.
- **Protection CSRF par en-tête `X-Requested-With`.** Simple et suffisante : un navigateur ne l’envoie pas en cross-site sans préflight CORS, et l’API n’autorise qu’une origine. Compromis : repose sur le respect de CORS par le navigateur.
- **Un utilisateur par espace.** Le modèle de tenant reste simple et la vérification est exacte. Compromis : pas d’appartenance à plusieurs organisations dans le MVP.
- **Comptes créés par l’administrateur, sans e-mail.** Pas d’infrastructure d’envoi de courriels. Compromis : le mot de passe initial doit être transmis hors bande, et il n’existe pas de réinitialisation.
- **Retards calculés à la lecture.** Toujours exacts, sans job de synchronisation. Compromis : pas d’index dédié sur l’échéance, acceptable à la taille d’un espace de PME.
- **Pagination par décalage** (`page`, `pageSize` ≤ 100). Simple pour l’interface. Compromis : les pages profondes deviennent plus coûteuses.
- **Jeu de données de démonstration opt-in.** Il ne s’insère que sur demande explicite, avec des comptes `.test`.
- **Exclusion GiST plutôt que contrôle applicatif seul.** La contrainte garantit RES-02 même si le verrou applicatif est contourné. Compromis : extension `btree_gist` requise et SQL spécifique à PostgreSQL.
- **« Aujourd’hui » en UTC.** Les règles de date (RES-01, retards, rappels) utilisent la date UTC du serveur. Compromis : pour un utilisateur à l’ouest de UTC, la date affichée peut différer d’un jour en début de soirée.
- **Notifications dans l’application, sans courriel.** Pas d’infrastructure d’envoi, cohérente avec des comptes sans e-mail. Compromis : il faut ouvrir l’application pour être prévenu ; le compteur se rafraîchit toutes les 60 secondes.
- **Rappels générés par un job dans le processus de l’API.** Toutes les 15 minutes, sans worker séparé, et idempotent grâce à la clé de déduplication. Compromis : chaque réplica exécute le job ; un worker dédié serait préférable à plus grande échelle.
- **Réservation d’un actif déjà prêté.** Autorisée : la réservation se réalise au retour de l’actif. Compromis : le collaborateur peut attendre un retour tardif.
- **QR code généré à la demande, en SVG.** Rien n’est stocké ; le code pointe vers `APP_ORIGIN` suivi de `/inventaire/{id}`. Compromis : une étiquette déjà imprimée pointe vers l’ancienne origine si `APP_ORIGIN` change.

## Limites connues

- Pas de réinitialisation ni de changement de mot de passe, pas d’invitation par e-mail (MVP).
- Un utilisateur ne peut appartenir qu’à un seul espace.
- Le rate limiting est en mémoire, par instance : avec plusieurs réplicas de l’API, il faudrait un stockage partagé.
- Les cookies de session sont `Secure` hors développement : l’application exige HTTPS dès qu’elle n’est pas servie sur `localhost`.
- Les migrations sont à avancer uniquement (pas de retour arrière automatique).
- Interface en français uniquement.
- Une réservation peut être créée pendant que l’actif est prêté ; elle ne se réalise qu’au retour.
- Les étiquettes s’impriment depuis le navigateur : aucun fichier PDF n’est généré.
- Les notifications ne sont pas poussées : elles s’affichent dans l’application, et le compteur se rafraîchit toutes les 60 secondes.

## Qualité et CI

- Pipeline GitHub Actions (`.github/workflows/ci.yml`) : formatage, build, tests unitaires, tests d’intégration PostgreSQL, build des images, puis parcours E2E sur la stack Compose.
- OpenAPI servie en développement, et en production seulement si `Documentation:Enabled` est vrai.
- Journaux JSON structurés avec `requestId` ; aucun mot de passe, jeton ni cookie journalisé.
- Sondes `/health/live` et `/health/ready` (cette dernière vérifie la base).

## Documentation

- [Spécification fonctionnelle](FUNCTIONAL_SPEC.md) : utilisateurs, écrans, parcours, règles métier et critères d’acceptation.
- [Spécification technique](TECHNICAL_SPEC.md) : architecture, schéma PostgreSQL, endpoints REST, intégrité, sécurité, tests et exploitation.
- [CLAUDE.md](CLAUDE.md) : conventions de travail, règles et commandes pour les contributions.

## Étapes de réalisation

- M1 — Auth, rôles et inventaire. **Livré.**
- M2 — Prêts et retours avec garanties SQL. **Livré.**
- M3 — Tableau des retards, filtres et tests. **Livré.**
- V2 — Réservations, étiquettes QR et notifications. **Livrée.**

## Licence

À choisir au moment de la publication (par exemple MIT pour un dépôt open source). Aucune licence n’est présumée pour ce projet.

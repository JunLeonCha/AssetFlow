# CLAUDE.md — AssetFlow

Guide de travail pour Claude Code dans ce dépôt. Il résume les trois documents de référence, qui restent la **source de vérité** :

- [README.md](README.md) — vision, périmètre MVP, démarrage, feuille de route (M1, M2, M3, V2).
- [FUNCTIONAL_SPEC.md](FUNCTIONAL_SPEC.md) — personas, pages, parcours, règles AS-01 à AS-07, RES-01 à RES-06, NOT-01, critères CA-01 à CA-05.
- [TECHNICAL_SPEC.md](TECHNICAL_SPEC.md) — architecture, schéma PostgreSQL, endpoints, intégrité, sécurité, tests, CI.

En cas de contradiction entre le code et ces documents, les documents priment. Signale l'écart au lieu de le contourner en silence.

## 1. Périmètre

- **Dans le MVP** : M1 (auth, rôles, inventaire), M2 (prêts et retours avec garanties SQL), M3 (tableau des retards, filtres, tests).
- **Dans la V2** (livrée) : réservations (RES-01 à RES-06), étiquettes QR, notifications dans l'application (NOT-01).
- **Hors périmètre, à ne pas implémenter sans demande explicite** : géolocalisation, scan RFID/QR mobile, amortissement et comptabilité, notifications par courriel ou push.
- Un actif désigne **une unité physique unique** (AS-01). Il n'y a pas de gestion de quantité.

## 2. Stack

| Couche | Choix |
|---|---|
| Backend | C# / .NET 10, ASP.NET Core Web API, EF Core 10, Npgsql, QRCoder (étiquettes SVG) |
| Base de données | PostgreSQL 17, source de vérité, migrations EF Core |
| Frontend | React, Vite, TypeScript (mode strict), Tailwind CSS, React Router |
| Tests | xUnit (domaine, application, intégration), Testcontainers PostgreSQL, Vitest + Testing Library, Playwright (E2E) |
| Déploiement | Dockerfiles multi-stage, `compose.yml` (`db`, `migrate`, `api`, `frontend`) |

## 3. Architecture

### 3.1 Clean Architecture et règle de dépendance

```text
API ──────────► Application ──────────► Domain
 └────────────► Infrastructure ─────────┘ (implémente les ports d'Application)
```

- **Domain** (`AssetFlow.Domain`) : entités, agrégats, value objects, politiques, exceptions métier. Aucune dépendance framework : ni EF Core, ni ASP.NET, ni `DateTime.Now`.
- **Application** (`AssetFlow.Application`) : cas d'usage (une classe par cas, méthode `ExecuteAsync`), DTO de sortie, ports (interfaces de repositories, unit of work, horloge, hachage, session courante). Aucun type EF ni HTTP.
- **Infrastructure** (`AssetFlow.Infrastructure`) : implémentations des ports (EF Core, Npgsql, PBKDF2, HMAC), `DbContext`, configurations, migrations, traduction des erreurs PostgreSQL en exceptions applicatives.
- **API** (`AssetFlow.Api`) : endpoints minimal API, authentification par session, middlewares (erreurs, CSRF, en-têtes de sécurité, identifiant de requête), composition racine. Aucune règle métier.

### 3.2 Contextes bornés (DDD)

| Contexte | Agrégats et entités | Dossier du domaine |
|---|---|---|
| Identité et accès | `Organization` (contient ses `Membership`), `User`, `Session` | `Identity/` |
| Inventaire | `Asset` et ses value objects (`InventoryCode`, `AssetName`, …) | `Inventory/` |
| Prêts | `Loan`, politique `LendingPolicy` | `Lending/` |
| Réservations | `Reservation`, value object `ReservationPeriod`, politique `ReservationPolicy` | `Reservations/` |
| Notifications | `Notification`, message adressé à un utilisateur | `Notifications/` |

- Les agrégats se référencent **par identifiant** (`AssetId`, `UserId`, `OrganizationId`), jamais par navigation.
- Toute modification passe par la racine de l'agrégat.
- Les value objects sont immuables, validés à la construction et comparés par valeur.
- Les invariants entre agrégats (un seul prêt actif par actif, actif non archivé, réservations actives sans chevauchement) reposent sur la **transaction avec verrou** de la couche application, doublée par les **contraintes PostgreSQL** comme filet final.

### 3.3 Organisation du code

```text
backend/
  src/AssetFlow.Domain | AssetFlow.Application | AssetFlow.Infrastructure | AssetFlow.Api
  tests/AssetFlow.Domain.Tests | AssetFlow.Application.Tests | AssetFlow.Api.Tests
frontend/
  src/app/        routeur (App.tsx), layout, gardes de route (guards.tsx)
  src/shared/     client HTTP typé (api/client.ts), composants UI (ui/), validation, formats
  src/features/   auth/, inventory/, lending/, members/ (un dossier par fonctionnalité)
  e2e/            parcours Playwright sur la stack Compose
```

Routes du frontend (libellés en français) : `/connexion`, `/inscription`, `/inventaire` (+ `/nouveau`, `/:assetId`), `/prets` (retards, en cours, retournés), `/prets/nouveau`, `/mes-emprunts`, `/collaborateurs` (administrateur), `/reservations` (gestionnaire), `/inventaire/:assetId/etiquette` (gestionnaire), `/notifications`.

## 4. Règles métier (non négociables)

| Règle | Où elle est appliquée |
|---|---|
| AS-01 Unité physique unique, pas de quantité | Modèle `Asset` |
| AS-02 Un seul prêt actif par actif (`returned_at IS NULL`) | `LendingPolicy`, verrou `FOR UPDATE` sur l'actif, index unique partiel `one_open_loan_per_asset` |
| AS-03 Actif archivé non prêtable ; actif prêté non archivable | `Asset`, `LendingPolicy`, verrou sur l'actif |
| AS-04 Retour réservé au gestionnaire et à l'administrateur ; historique jamais supprimé | Cas d'usage `ReturnLoan` ; aucun endpoint de suppression |
| AS-05 Échéance postérieure ou égale au début du prêt | `Loan` (validation) + contrainte `CHECK` SQL |
| AS-06 Retard calculé à la lecture (`due_at < now()` et `returned_at IS NULL`) | `Loan.IsOverdueAt(now)` ; aucune colonne « en retard » |
| AS-07 Code d'inventaire unique par organisation ; accès tenant systématique | Contrainte `UNIQUE (organization_id, inventory_code)` ; filtre `organization_id` sur chaque requête |
| RES-01 Réservation future, fin ≥ début, au plus 365 jours après le début | `ReservationPeriod` (domaine) |
| RES-02 Deux réservations actives d'un même actif ne se chevauchent pas (bornes incluses) | `ReservationPolicy` sous verrou `FOR UPDATE` sur l'actif ; contrainte d'exclusion GiST `ex_reservations_asset_period` ; erreur `RESERVATION_CONFLICT` |
| RES-03 Actif archivé non réservable ; actif avec réservation active non archivable | `CreateReservationUseCase` (`ASSET_ARCHIVED`) ; `ReservationPolicy.EnsureAssetCanBeArchived` (`ASSET_HAS_RESERVATIONS`) |
| RES-04 Annulation sans effacement ; une réservation ne s'annule qu'une fois | `Reservation` (`cancelled_at`), erreur `RESERVATION_NOT_ACTIVE` |
| RES-05 Un prêt ne couvre pas une réservation active qu'il n'honore pas | `ReservationPolicy.EnsureLoanDoesNotConflict`, dans `LendAssetUseCase` sous le verrou de l'actif |
| RES-06 Un prêt peut honorer la réservation de son emprunteur | `LendAssetUseCase` (`RESERVATION_BORROWER_MISMATCH` pour un autre collaborateur) ; `fulfilled_by_loan_id` |
| NOT-01 Une notification est créée au plus une fois par événement | Clé `dedupe_key` unique, `INSERT … ON CONFLICT DO NOTHING` |

Critères d'acceptation à couvrir par des tests :

- **CA-01** : deux prêts simultanés sur le même actif créent un seul prêt ; le second reçoit HTTP 409.
- **CA-02** : un retour rend l'actif disponible sans effacer l'ancien emprunt.
- **CA-03** : un prêt sur un actif archivé est refusé.
- **CA-04** : un collaborateur ne modifie pas l'inventaire et ne voit pas les emprunts d'une autre organisation.
- **CA-05** : deux réservations simultanées qui se chevauchent sur un même actif : une seule est créée, la seconde reçoit HTTP 409.

## 5. Droits

Rôles stockés et renvoyés par l'API : `MEMBER` (collaborateur), `MANAGER` (gestionnaire), `ADMIN` (administrateur). L'administrateur possède tous les droits du gestionnaire.

| Action | MEMBER | MANAGER | ADMIN |
|---|:-:|:-:|:-:|
| Voir ses propres emprunts | oui | oui | oui |
| Consulter l'inventaire, la fiche et l'historique | non | oui | oui |
| Créer, modifier, archiver un actif | non | oui | oui |
| Prêter, enregistrer un retour | non | oui | oui |
| Voir tous les prêts et les retards | non | oui | oui |
| Lister les collaborateurs (choix de l'emprunteur) | non | oui | oui |
| Créer un compte collaborateur, changer un rôle | non | non | oui |
| Réserver un actif, annuler une réservation, voir toutes les réservations | non | oui | oui |
| Imprimer l'étiquette QR d'un actif | non | oui | oui |
| Voir ses réservations et ses notifications | oui | oui | oui |

Les droits sont vérifiés dans les **cas d'usage** à partir de `ICurrentUser`. Masquer un bouton dans l'interface ne suffit jamais.

## 6. Sécurité

- **Session** : jeton opaque aléatoire de 256 bits dans le cookie `af_session` (`HttpOnly`, `SameSite=Lax`, `Secure` hors développement). Seul son HMAC-SHA256, calculé avec `SESSION_SECRET`, est stocké en base. Un nouveau jeton est émis à chaque connexion.
- **Mots de passe** : PBKDF2-HMAC-SHA256, 600 000 itérations, sel aléatoire. Longueur de 12 à 128 caractères. Un utilisateur inconnu déclenche tout de même une vérification factice, pour qu'on ne puisse pas énumérer les comptes au temps de réponse.
- **CSRF** : toute requête non sûre (`POST`, `PATCH`, `DELETE`) sous `/api` porte l'en-tête `X-Requested-With`. Le client web l'envoie systématiquement.
- **Tenant** : `organization_id` et l'identité viennent de la session, **jamais du corps de requête**. Une ressource hors tenant renvoie 404 sans aucun détail.
- **SQL** : LINQ / EF Core ou requêtes paramétrées uniquement. Aucune concaténation de données utilisateur.
- **Entrées** : taille du corps limitée (Kestrel), `pageSize` plafonné à 100, rate limiting sur `/api/v1/auth/*` et global.
- **Secrets** : rien dans le code, les journaux ou les images. `.env` n'est jamais commité ; `.env.example` ne contient que des placeholders. La valeur `change-me` fait échouer le démarrage en production.
- **Journaux** : JSON structuré avec `requestId`. Jamais de mot de passe, de jeton ni de cookie.

## 7. Conventions d'API

- Préfixe `/api/v1`, JSON en camelCase, enums en MAJUSCULES (`MANAGER`, `LOANED`, `OVERDUE`).
- Listes paginées : `{ "items": [], "page": 1, "pageSize": 20, "total": 0 }`. Pas de curseur sur ces listes.
- Erreurs : `{ "error": { "code", "message", "requestId", "fields"? } }`. `fields` n'apparaît que sur `VALIDATION_ERROR` et contient `{ "champ": ["message"] }`.
- Codes HTTP : 400 validation, 401 non connecté, 403 non autorisé, 404 absent ou hors tenant, 409 conflit ou transition interdite, 413 corps trop grand, 429 quota, 500 erreur non prévue.
- Messages destinés à l'utilisateur en français. Les `code` sont stables et en anglais. Codes métier : `ASSET_ALREADY_LOANED`, `ASSET_ARCHIVED`, `ASSET_ON_LOAN`, `ASSET_ALREADY_ARCHIVED`, `LOAN_ALREADY_RETURNED`, `INVENTORY_CODE_TAKEN`, `EMAIL_ALREADY_USED`, `LAST_ADMIN_REQUIRED`, `ALREADY_MEMBER`, `INVALID_CREDENTIALS`, `CONCURRENT_UPDATE`, `RESERVATION_CONFLICT`, `RESERVATION_NOT_ACTIVE`, `RESERVATION_BORROWER_MISMATCH`, `ASSET_HAS_RESERVATIONS`. Codes techniques : `VALIDATION_ERROR`, `UNAUTHENTICATED`, `FORBIDDEN`, `NOT_FOUND`, `CSRF_HEADER_MISSING`, `RATE_LIMITED`, `PAYLOAD_TOO_LARGE`, `INVALID_REQUEST`, `INTERNAL_ERROR`.

## 8. Décisions prises

Garder ces choix cohérents. Toute nouvelle décision structurante va dans la section « Décisions / trade-offs » du README.

- Un utilisateur appartient à **un seul espace** (`UNIQUE (user_id)` sur `memberships`). L'inscription crée un espace dont l'auteur devient administrateur.
- Pas d'invitation par e-mail dans le MVP : l'administrateur crée les comptes collaborateurs avec un mot de passe initial. Pas de réinitialisation de mot de passe.
- Le collaborateur ne voit que ses propres emprunts, réservations et notifications, et n'accède pas au catalogue. Le persona le décrit comme « celui qui voit les équipements qui lui sont prêtés ».
- L'échéance est saisie comme une date. Le client l'envoie sous forme de fin de journée locale (ISO 8601 avec décalage). Le serveur la compare à l'instant du prêt (AS-05).
- Le serveur renvoie la première erreur de validation d'un champ. Le client valide l'ensemble des champs avant l'envoi.
- Un actif archivé peut encore être corrigé (métadonnées), mais jamais prêté.
- Les migrations EF Core vivent dans `AssetFlow.Infrastructure/Persistence/Migrations`. Le service `migrate` les applique avant `api`. L'index partiel et les `CHECK` sont déclarés dans le modèle EF.
- Les données de démonstration sont synthétiques et ne sont insérées que si on le demande explicitement (`--seed-demo` ou `Demo:Seed`, variable `DEMO_SEED` dans Compose).
- Le `DbContext` lit `ConnectionStrings:Default` à sa création, pas à l'enregistrement des services : les tests d'intégration injectent leur configuration après coup.
- Les requêtes de lecture de l'emprunt n'utilisent pas de projection contenant une entité suivie par un `Where` ultérieur : EF Core ne sait pas la traduire. Filtrer et trier sur l'entité, puis charger les noms séparément.
- Les paramètres SQL facultatifs passent en `::text` (PostgreSQL ne devine pas le type d'un `NULL` seul).
- Une réservation couvre des jours entiers, bornes incluses, sur 365 jours au plus. « Aujourd'hui » est la date UTC fournie par `IClock`. Compromis : pour un utilisateur à l'ouest de UTC, la date peut différer d'un jour en début de soirée.
- Un actif peut être réservé pendant qu'il est prêté ; la réservation se réalise au retour. Le chevauchement est refusé par le verrou applicatif, puis par la contrainte d'exclusion GiST (extension `btree_gist`) comme filet final.
- Notifications dans l'application uniquement, sans courriel ni push, cohérent avec des comptes sans e-mail. Les rappels de retard et de début de réservation sont générés par un job de l'API toutes les 15 minutes (`Notifications:Enabled`, `Notifications:IntervalMinutes`), idempotent grâce à `dedupe_key`.
- L'étiquette est un QR code SVG généré à la demande, qui pointe vers `APP_ORIGIN/inventaire/{id}` ; rien n'est stocké.

## 9. Tests

- **Domaine** (xUnit, sans infrastructure) : chaque règle AS-xx et chaque transition d'état a au moins un test.
- **Application** (xUnit, fakes en mémoire) : droits par rôle, isolation par tenant, orchestration des cas d'usage.
- **Intégration** (PostgreSQL réel via Testcontainers) : contraintes SQL, index partiel, contrainte d'exclusion des réservations, verrou `FOR UPDATE`, CA-01 et CA-05 avec requêtes simultanées, archivage concurrent d'un prêt, endpoints de bout en bout.
- **Frontend** (Vitest + Testing Library) : validation des formulaires, états vide / chargement / erreur, protection contre le double envoi, client HTTP.
- **E2E** (Playwright) : création d'un actif, prêt, retard visible, retour, droits par rôle, réservation avec notification et étiquette QR.
- Un bug de concurrence ou de droits se corrige d'abord par un test qui échoue.
- Viser la couverture des invariants et des permissions, pas un pourcentage.

## 10. Commandes

```bash
# Backend (depuis la racine du dépôt)
dotnet build backend/AssetFlow.slnx
dotnet test backend/AssetFlow.slnx
dotnet format backend/AssetFlow.slnx --verify-no-changes

# Frontend (depuis frontend/)
npm ci
npm run dev                                  # Vite sur http://localhost:5173, /api proxifié vers l'API (5080)
npm run lint && npm run typecheck && npm run format:check && npm test && npm run build
npm run e2e                                  # Playwright, nécessite la stack Compose avec DEMO_SEED=true

# Stack complète
cp .env.example .env                         # puis remplacer les valeurs « change-me »
docker compose up --build -d
docker compose ps

# Exploitation (exécuté par le service migrate avant l'API)
dotnet run --project backend/src/AssetFlow.Api -- --migrate --seed-demo
```

Tests d'intégration : Testcontainers démarre un PostgreSQL éphémère. Sans Docker, définir `ASSETFLOW_TEST_CONNECTION_STRING` vers un serveur PostgreSQL autorisant `CREATE DATABASE` ; chaque exécution crée et supprime sa propre base.

Migrations : `dotnet ef` est installé en local (`backend/dotnet-tools.json`). Ajouter une migration avec `dotnet tool run dotnet-ef migrations add <Nom> --project src/AssetFlow.Infrastructure --startup-project src/AssetFlow.Api --output-dir Persistence/Migrations`.

## 11. Conventions de code

- **C#** : `Nullable` activé, `TreatWarningsAsErrors` activé, namespaces à portée de fichier, classes `sealed` par défaut, `record` pour les DTO et les commandes, `CancellationToken` propagé jusqu'à l'infrastructure, `IClock` plutôt que `DateTime.UtcNow`, aucun état statique mutable.
- **TypeScript** : mode `strict`, pas de `any` (utiliser `unknown` et un garde de type), un composant par fichier, appels HTTP uniquement via `shared/api`, états `loading | error | empty | ready` explicites.
- **Nommage** : identifiants en anglais, textes d'interface et messages en français. Les commentaires sont rares et expliquent le *pourquoi* (par exemple, pourquoi `FOR UPDATE`).
- **Formatage** : `dotnet format` côté backend, ESLint et Prettier côté frontend, tous vérifiés en CI.
- Une migration déjà appliquée ne se modifie pas : on en ajoute une nouvelle.

## 12. À ne pas faire

- Ne pas calculer les retards dans une colonne ou un job (AS-06).
- Ne pas mettre de logique métier dans les endpoints, les contrôleurs ni le frontend seul.
- Ne pas renvoyer une entité EF ou une entité de domaine à l'API : toujours un DTO.
- Ne pas supprimer physiquement un prêt, ni un actif qui a déjà été prêté.
- Ne pas ajouter de dépendance sans raison claire.
- Ne pas commiter `.env`, de secret ni de donnée réelle. Le jeu de données reste synthétique.

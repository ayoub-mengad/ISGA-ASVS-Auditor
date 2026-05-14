# ISGA ASVS Security Auditor

> Plateforme d'audit de sécurité applicative basée sur le référentiel OWASP ASVS 4.0 — Projet de pratique .NET avancé avec intégration IA.

---

## Informations académiques

| | |
|---|---|
| **Étudiant** | Ayoub Mengad |
| **Niveau** | 3ème année — Cycle Ingénieur |
| **Filière** | Développement Web et Mobile |
| **École** | ISGA (Institut Supérieur de Génie Appliqué) |
| **Encadrant** | EL HABIB Ben Lahmar |
| **Année académique** | 2025–2026 |

---

## Objectif du projet

Ce projet a pour but de **pratiquer le développement .NET avancé** en construisant une application enterprise complète intégrant :

- Architecture Clean (Controllers / Services / Repositories / DTOs)
- Entity Framework Core avec migrations
- ASP.NET Core Identity (authentification & rôles)
- Import de fichiers CSV et XLSX
- Génération de rapports PDF
- Intégration d'un assistant IA (Anthropic Claude / OpenAI)
- Interface professionnelle IBM Carbon Design System

---

## Stack technique

| Couche | Technologies |
|--------|-------------|
| **Backend** | ASP.NET Core MVC (.NET 10), C# |
| **ORM** | Entity Framework Core 9 |
| **Base de données** | SQLite (dev) · SQL Server (prod) |
| **Authentification** | ASP.NET Core Identity |
| **Import fichiers** | CsvHelper · ClosedXML (XLSX) |
| **Export PDF** | iText7 |
| **Logging** | Serilog |
| **UI/UX** | IBM Carbon Design System |
| **Charts** | Chart.js 4 |
| **IA** | Anthropic Claude · OpenAI GPT |

---

## Fonctionnalités

### Module ASVS
- Import du référentiel OWASP ASVS 4.0 via fichier `.xlsx` ou `.csv`
- 286 exigences de sécurité organisées en 14 chapitres (V1–V14)
- Consultation publique du référentiel avec recherche et filtrage

### Module Assessment
- Création d'évaluations de sécurité par niveau ASVS (L1 / L2 / L3)
- Marquage de chaque exigence : **Valide** · **Non Valide** · **Non Applicable** · **En Attente**
- Sauvegarde automatique des réponses via API AJAX

### Reporting
- Tableau de bord analytique avec graphiques Chart.js
- Rapport de conformité : score de sécurité, niveau de maturité, niveau de risque
- Analyse chapitre par chapitre
- Identification des zones de faiblesse
- Export PDF — rapport complet et résumé exécutif

### Assistant IA
- Explication de chaque exigence ASVS
- Guide de remédiation personnalisé
- Chat contextuel par exigence
- Compatible Anthropic Claude & OpenAI (configurable via `appsettings.json`)

### Administration
- Gestion des utilisateurs et des rôles (Admin / Auditor / Viewer)
- Historique des imports de fichiers
- Journal d'audit complet des actions

---

## Installation et démarrage

### Prérequis
- [.NET 10 SDK](https://dotnet.microsoft.com/download)
- Git

### Cloner et lancer

```bash
git clone git@github.com:ayoub-mengad/ISGA-ASVS-Auditor.git
cd ISGA-ASVS-Auditor/ASVSSecurityAuditor

dotnet run
```

L'application démarre sur `http://localhost:5194` et crée automatiquement la base SQLite.

### Compte administrateur par défaut

| Champ | Valeur |
|-------|--------|
| Email | `admin@asvs-auditor.local` |
| Mot de passe | `Admin@12345!` |

> **Recommandé :** Changer le mot de passe après la première connexion.

### Importer les exigences ASVS

1. Connectez-vous en tant qu'administrateur
2. Accédez à **Admin → Import**
3. Uploadez le fichier `ASVS 4.0 Checklist (template).xlsx` (ou un CSV OWASP ASVS)
4. Les 286 exigences sont importées automatiquement

### Activer l'assistant IA (optionnel)

Dans `appsettings.Development.json` :

```json
{
  "AI": {
    "Provider": "anthropic",
    "Model": "claude-3-haiku-20240307",
    "ApiKey": "sk-ant-..."
  }
}
```

---

## Structure du projet

```
ASVSSecurityAuditor/
├── Controllers/          — Contrôleurs MVC
├── Data/                 — DbContext + SeedData
├── Migrations/           — Migrations EF Core
├── Middleware/           — AuditMiddleware
├── Models/
│   ├── Entities/         — Entités domaine
│   ├── DTOs/             — Objets de transfert
│   └── ViewModels/       — Modèles de vue
├── Repositories/         — Couche d'accès aux données
├── Services/             — Logique métier
├── Views/                — Vues Razor (Carbon Design System)
└── wwwroot/              — Assets statiques (CSS / JS)
```

---

## Référentiel OWASP ASVS

Ce projet s'appuie sur l'**Application Security Verification Standard (ASVS) version 4.0** de l'OWASP.

| Chapitre | Domaine |
|----------|---------|
| V1 | Architecture, Design et Modélisation des menaces |
| V2 | Authentification |
| V3 | Gestion des sessions |
| V4 | Contrôle d'accès |
| V5 | Validation, Sanitisation et Encodage |
| V6 | Cryptographie |
| V7 | Gestion des erreurs et Journalisation |
| V8 | Protection des données |
| V9 | Communications |
| V10 | Code malveillant |
| V11 | Logique métier |
| V12 | Fichiers et Ressources |
| V13 | API et Services Web |
| V14 | Configuration |

---

## Licence

Projet académique — ISGA 2025–2026. Usage éducatif uniquement.

---

<p align="center">
  Réalisé par <strong>Ayoub Mengad</strong> · Encadré par <strong>EL HABIB Ben Lahmar</strong><br>
  ISGA — Ingénierie Développement Web et Mobile · 2025–2026
</p>

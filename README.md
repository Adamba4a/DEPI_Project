# 🏥 MedicineFinder

**DEPI Project — Data Engineering Track**

A full-stack application to search for medicines across pharmacies, compare prices, check availability, find alternatives, and reserve medicines — with a data pipeline backend for real-time stock tracking and shortage prediction.

---

## 📂 Project Structure

```
DEPI_Project/
├── backend/                          # ASP.NET Core 8 Web API
│   ├── MedicineFinder.sln            # Solution file
│   ├── MedicineFinder.API/           # Web API layer (controllers, middleware, startup)
│   │   ├── Controllers/              #   API endpoints
│   │   ├── Middleware/               #   Custom middleware (error handling, etc.)
│   │   ├── Extensions/               #   Service registration extensions
│   │   ├── Program.cs                #   App entry point & DI configuration
│   │   ├── appsettings.json          #   Configuration (DB, JWT, CORS)
│   │   └── Properties/
│   │       └── launchSettings.json   #   Dev server profiles
│   ├── MedicineFinder.Core/          # Domain layer (models, DTOs, interfaces)
│   │   ├── Models/                   #   Entity classes (mapped from ER diagram)
│   │   ├── DTOs/                     #   Request/response data transfer objects
│   │   │   ├── Auth/
│   │   │   ├── Medicine/
│   │   │   ├── Pharmacy/
│   │   │   ├── Reservation/
│   │   │   └── Report/
│   │   └── Interfaces/               #   Service contracts
│   ├── MedicineFinder.Infrastructure/ # Data & service layer
│   │   ├── Data/
│   │   │   └── AppDbContext.cs       #   EF Core DbContext (all 16 tables mapped)
│   │   ├── Repositories/             #   (Optional) repository pattern
│   │   └── Services/                 #   Service implementations
│   │       ├── AuthService.cs
│   │       ├── JwtService.cs
│   │       ├── MedicineService.cs
│   │       ├── PharmacyService.cs
│   │       └── ReservationService.cs
│   └── MedicineFinder.Tests/         # xUnit test project
│
├── frontend/                         # React + TypeScript (Vite scaffold placeholder)
│   └── README.md                     #   Setup instructions & API reference
│
├── database/                         # Database reference files
│   ├── schema.sql                    #   Full SQL Server schema (16 tables from ER diagram)
│   ├── migrations/                   #   Future migration scripts
│   └── seeds/                        #   Future seed data
│
├── docs/                             # Project documentation
│   ├── design/                       #   Architecture, UI/UX, ER diagram, sequence diagrams
│   └── api/                          #   API documentation (auto-generated via Swagger)
│
├── .gitignore                        # .NET + Node.js + IDE ignores
└── README.md                         # ← You are here
```

---

## 🚀 Getting Started

### Prerequisites

| Tool       | Version       | Purpose              |
|------------|---------------|----------------------|
| .NET SDK   | 8.0+          | Backend              |
| Node.js    | 18+ (LTS)     | Frontend             |
| SQL Server | 2022 Express/Developer+ | Database       |
| pnpm       | 9+            | Frontend packages    |

### 1. Database

Create an empty `MedicineFinder` database in SQL Server Management Studio, then import the schema:

```bash
sqlcmd -S localhost\\SQLEXPRESS -E -d MedicineFinder -i database/schema.sql
```

### 2. Backend

```bash
cd backend
dotnet restore
dotnet run --project MedicineFinder.API
```

The API starts at **http://localhost:5000** with Swagger UI at **http://localhost:5000/swagger**.

> **Configuration:** Edit `backend/MedicineFinder.API/appsettings.Development.json` to set your SQL Server connection string and JWT secret.

### 3. Frontend

```bash
cd frontend
pnpm create vite . --template react-ts
pnpm install
pnpm dev
```

The frontend starts at **http://localhost:5173** by default and proxies API calls to `localhost:5000`.

---

## 🔌 API Endpoints

| Method   | Endpoint                             | Auth | Description                     |
|----------|--------------------------------------|------|---------------------------------|
| `POST`   | `/api/auth/register`                 | ❌   | Register new patient            |
| `POST`   | `/api/auth/login`                    | ❌   | Login → JWT token               |
| `GET`    | `/api/medicines?query=&dosageForm=`  | ❌   | Search medicines                |
| `GET`    | `/api/medicines/{id}`                | ❌   | Medicine detail + alternatives  |
| `GET`    | `/api/medicines/{id}/alternatives`   | ❌   | Alternative medicines           |
| `GET`    | `/api/pharmacies?city=&name=`        | ❌   | Search pharmacies               |
| `GET`    | `/api/pharmacies/{id}`               | ❌   | Pharmacy detail + hours         |
| `POST`   | `/api/reservations`                  | ✅   | Reserve a listing               |
| `GET`    | `/api/reservations/mine`             | ✅   | My reservations                 |
| `DELETE` | `/api/reservations/{id}`             | ✅   | Cancel reservation              |
| `GET`    | `/api/health`                        | ❌   | Health check                    |

---

## 🗄️ Database Schema (16 Tables)

Mapped from the ER diagram — see `docs/design/ER_Diagram.png` and `database/schema.sql`.

| Table                      | Description                                     |
|----------------------------|-------------------------------------------------|
| `active_ingredient`        | Active pharmaceutical ingredients               |
| `medicine`                 | Medicine catalog (name, brand, dosage, form)     |
| `provider`                 | Pharmacies (name, city, coordinates)             |
| `operating_hours`          | Pharmacy opening hours per day                   |
| `listing`                  | Medicine × Pharmacy price listing                |
| `alternative`              | Medicine substitution relationships              |
| `patient`                  | User accounts (hashed passwords)                 |
| `session`                  | JWT session tracking                             |
| `price_observation`        | Historical price snapshots                       |
| `availability_observation` | Historical availability snapshots                |
| `stock_history`            | Stock level changes over time                    |
| `reservation`              | Patient medicine reservations                    |
| `shortage_predictions`     | ML-driven shortage alerts                        |
| `user_location`            | Patient GPS coordinates                          |
| `issue_report`             | Patient feedback / pharmacy accountability       |
| `waitlist`                 | Notify-when-available waitlist                   |

---

## 🏗️ Architecture

```
┌───────────────┐     ┌──────────────────┐     ┌─────────────┐
│ React + Vite  │────▶│  ASP.NET Core    │────▶│ SQL Server  │
│   Frontend    │ API │  Web API (.NET 8) │ EF  │  Database   │
│  :5173        │     │  :5000           │Core │             │
└───────────────┘     └──────────────────┘     └─────────────┘
                              │
                      ┌───────┴────────┐
                      │  Data Pipeline  │  ← Separate team
                      │  (Airflow, ETL) │    (not in this repo)
                      └────────────────┘
```

**Clean Architecture Layers:**
- **API** — Controllers, middleware, Swagger, auth config
- **Core** — Models, DTOs, interfaces (zero dependencies)
- **Infrastructure** — EF Core DbContext, service implementations, JWT

---

## 👥 Team

| Role                                      | Member |
|-------------------------------------------|--------|
| Data Acquisition & Ingestion              | Adam   |
| ETL & Data Processing                     | Radwa  |
| Data Storage & Database Management        | Rawan  |
| Workflow Orchestration & Automation       | Eyad   |
| Data Warehouse                            | Asmaa  |

---

## 📄 License

This project is part of the DEPI Data Engineering track curriculum.

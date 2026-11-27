# Frontend - React + TypeScript

> **This directory is a placeholder.** Initialize the client as a React application with Vite.

## Quick Setup

```bash
cd frontend
pnpm create vite . --template react-ts
pnpm install
pnpm add react-router-dom
pnpm dev
```

This creates a React application with:

- **TypeScript** - type safety
- **Vite** - development server and production build tooling
- **React Router** - client-side page navigation
- **`src/` directory** - application code

## Recommended Structure After Init

```
frontend/
├── src/
│   ├── main.tsx                # React entry point
│   ├── App.tsx                 # Application shell and route outlet
│   ├── pages/                  # Route-level components
│   │   ├── HomePage.tsx
│   │   ├── LoginPage.tsx
│   │   ├── RegisterPage.tsx
│   │   ├── MedicinesPage.tsx
│   │   ├── MedicineDetailPage.tsx
│   │   ├── PharmaciesPage.tsx
│   │   ├── ReservationsPage.tsx
│   │   └── ReportsPage.tsx
│   ├── components/             # Reusable UI components
│   │   ├── ui/                 # Buttons, inputs, cards, etc.
│   │   ├── layout/             # Navbar, footer, sidebar
│   │   └── medicine/           # Medicine-specific components
│   ├── lib/
│   │   ├── api.ts              # fetch/Axios wrapper for the backend
│   │   └── auth.ts             # Token management
│   ├── hooks/                  # Custom React hooks
│   ├── types/
│   │   └── index.ts            # Types matching backend DTOs
│   └── styles/
│       └── globals.css
├── public/
├── vite.config.ts
├── tsconfig.json
└── package.json
```

## Backend Connection

The backend API runs on `http://localhost:5000`. Configure Vite to proxy API calls in `vite.config.ts`:

```ts
import { defineConfig } from 'vite';
import react from '@vitejs/plugin-react';

export default defineConfig({
  plugins: [react()],
  server: {
    proxy: {
      '/api': 'http://localhost:5000',
    },
  },
});
```

## Available API Endpoints

| Method | Endpoint | Auth | Description |
|---|---|---|---|
| `POST` | `/api/auth/register` | No | Register new patient |
| `POST` | `/api/auth/login` | No | Login, returns JWT |
| `GET` | `/api/medicines?query=...` | No | Search medicines |
| `GET` | `/api/medicines/{id}` | No | Medicine detail and alternatives |
| `GET` | `/api/medicines/{id}/alternatives` | No | Alternative medicines |
| `GET` | `/api/pharmacies?city=...` | No | Search pharmacies |
| `GET` | `/api/pharmacies/{id}` | No | Pharmacy details |
| `POST` | `/api/reservations` | Yes | Reserve a listing |
| `GET` | `/api/reservations/mine` | Yes | Current user's reservations |
| `DELETE` | `/api/reservations/{id}` | Yes | Cancel reservation |
| `GET` | `/api/health` | No | Health check |

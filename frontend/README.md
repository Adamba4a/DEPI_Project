# Frontend — Next.js + React + TypeScript

> **This directory is a placeholder.** Run the Next.js scaffolding command below to initialize the frontend project.

## Quick Setup

```bash
cd frontend
npx create-next-app@latest . --typescript --tailwind --eslint --app --src-dir --import-alias "@/*"
```

This creates a Next.js 14+ app with:
- **TypeScript** — type safety
- **Tailwind CSS** — utility-first styling
- **ESLint** — code quality
- **App Router** — the modern Next.js routing pattern
- **`src/` directory** — clean project organization
- **`@/*` import alias** — convenient imports

## Recommended Structure After Init

```
frontend/
├── src/
│   ├── app/                    # App Router pages & layouts
│   │   ├── layout.tsx
│   │   ├── page.tsx            # Home / search page
│   │   ├── login/
│   │   ├── register/
│   │   ├── medicines/
│   │   │   ├── page.tsx        # Search results
│   │   │   └── [id]/page.tsx   # Medicine detail
│   │   ├── pharmacies/
│   │   ├── reservations/
│   │   └── reports/
│   ├── components/             # Reusable UI components
│   │   ├── ui/                 # Buttons, inputs, cards, etc.
│   │   ├── layout/             # Navbar, Footer, Sidebar
│   │   └── medicine/           # Medicine-specific components
│   ├── lib/                    # Utility functions
│   │   ├── api.ts              # Axios/fetch wrapper for backend
│   │   └── auth.ts             # Token management
│   ├── hooks/                  # Custom React hooks
│   ├── types/                  # TypeScript type definitions
│   │   └── index.ts            # Shared types matching backend DTOs
│   └── styles/
│       └── globals.css
├── public/
├── next.config.js
├── tailwind.config.ts
├── tsconfig.json
└── package.json
```

## Backend Connection

The backend API runs on `http://localhost:5000`. Add a proxy config in `next.config.js`:

```js
/** @type {import('next').NextConfig} */
const nextConfig = {
  async rewrites() {
    return [
      {
        source: '/api/:path*',
        destination: 'http://localhost:5000/api/:path*',
      },
    ];
  },
};

module.exports = nextConfig;
```

## Available API Endpoints

| Method   | Endpoint                          | Auth     | Description                        |
|----------|-----------------------------------|----------|------------------------------------|
| `POST`   | `/api/auth/register`              | No       | Register new patient               |
| `POST`   | `/api/auth/login`                 | No       | Login, returns JWT                 |
| `GET`    | `/api/medicines?query=...`        | No       | Search medicines                   |
| `GET`    | `/api/medicines/{id}`             | No       | Medicine detail + alternatives     |
| `GET`    | `/api/medicines/{id}/alternatives`| No       | Alternative medicines              |
| `GET`    | `/api/pharmacies?city=...`        | No       | Search pharmacies                  |
| `GET`    | `/api/pharmacies/{id}`            | No       | Pharmacy detail + hours            |
| `POST`   | `/api/reservations`               | Yes      | Reserve a listing                  |
| `GET`    | `/api/reservations/mine`          | Yes      | My reservations                    |
| `DELETE` | `/api/reservations/{id}`          | Yes      | Cancel reservation                 |
| `GET`    | `/api/health`                     | No       | Health check                       |

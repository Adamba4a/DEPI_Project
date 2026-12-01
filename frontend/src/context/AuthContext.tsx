import { createContext, useContext, useState, type ReactNode } from 'react';
import { authApi, clearStoredAuth, getStoredAuth, setStoredAuth } from '@/lib/api';
import type { AuthUser } from '@/types';

interface AuthContextValue {
  user: AuthUser | null;
  isAuthenticated: boolean;
  loginWithAuthResponse: (auth: AuthUser) => void;
  logout: () => Promise<void>;
}

const AuthContext = createContext<AuthContextValue | undefined>(undefined);

export function AuthProvider({ children }: { children: ReactNode }) {
  const [user, setUser] = useState<AuthUser | null>(() => getStoredAuth());

  const loginWithAuthResponse = (auth: AuthUser) => {
    setStoredAuth(auth);
    setUser(auth);
  };

  const logout = async () => {
    try {
      if (getStoredAuth()?.token) {
        await authApi.logout();
      }
    } catch {
      // Ignore network/401 errors during logout; always clear local session
    } finally {
      clearStoredAuth();
      setUser(null);
    }
  };

  return (
    <AuthContext.Provider
      value={{
        user,
        isAuthenticated: user !== null,
        loginWithAuthResponse,
        logout,
      }}
    >
      {children}
    </AuthContext.Provider>
  );
}

export function useAuth(): AuthContextValue {
  const ctx = useContext(AuthContext);
  if (!ctx) {
    throw new Error('useAuth must be used inside AuthProvider');
  }
  return ctx;
}

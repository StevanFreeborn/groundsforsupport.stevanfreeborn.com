import { useState, useEffect } from 'react';

export interface User {
  userId: number;
  username: string;
  role: string;
  isAdmin: boolean;
}

export type AuthState =
  | { status: 'loading' }
  | { status: 'authenticated'; user: User }
  | { status: 'unauthenticated' };

export function useAuth() {
  const [authState, setAuthState] = useState<AuthState>({ status: 'loading' });
  const [isLoggingOut, setIsLoggingOut] = useState<boolean>(false);

  useEffect(() => {
    let isMounted = true;

    async function checkAuth() {
      try {
        const res = await fetch('/auth/me');

        if (!isMounted) {
          return;
        }

        if (res.ok) {
          const user = (await res.json()) as User;
          setAuthState({ status: 'authenticated', user });
        } else {
          setAuthState({ status: 'unauthenticated' });
        }
      } catch {
        if (isMounted) {
          setAuthState({ status: 'unauthenticated' });
        }
      }
    }

    void checkAuth();

    return () => {
      isMounted = false;
    };
  }, []);

  async function logout() {
    setIsLoggingOut(true);

    try {
      const res = await fetch('/auth/logout', { method: 'POST' });

      if (res.ok) {
        setAuthState({ status: 'unauthenticated' });
      }
    } catch (err) {
      console.error('Failed to log out', err);
    } finally {
      setIsLoggingOut(false);
    }
  }

  return { authState, logout, isLoggingOut };
}

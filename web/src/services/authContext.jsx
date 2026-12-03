import { createContext, useContext, useState } from 'react';
import {
  authApi,
  clearAuthSession,
  getStoredToken,
  getStoredUser,
  saveAuthSession
} from './apiClient';

const AuthContext = createContext(null);

export function AuthProvider({ children }) {
  const [token, setToken] = useState(() => getStoredToken());
  const [user, setUser] = useState(() => getStoredUser());

  const setSession = (authResponse) => {
    saveAuthSession(authResponse.token, authResponse.user);
    setToken(authResponse.token);
    setUser(authResponse.user);
  };

  const logout = () => {
    clearAuthSession();
    setToken(null);
    setUser(null);
  };

  const refreshProfile = async () => {
    if (!getStoredToken()) return null;
    const profile = await authApi.getProfile();
    saveAuthSession(getStoredToken(), profile);
    setUser(profile);
    return profile;
  };

  return (
    <AuthContext.Provider value={{ token, user, setSession, logout, refreshProfile }}>
      {children}
    </AuthContext.Provider>
  );
}

export function useAuth() {
  const ctx = useContext(AuthContext);
  if (!ctx) {
    throw new Error('useAuth must be used inside AuthProvider');
  }
  return ctx;
}

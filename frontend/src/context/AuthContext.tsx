import React, { createContext, useContext, useEffect, useState } from 'react';
import { apiRequest, setApiToken, setUnauthorizedHandler } from '../services/api';
import { ScreenId, ThongBaoItem, UserSession } from '../types';

interface AuthContextValue {
  user: UserSession | null;
  activeScreen: ScreenId;
  activePeriodId: string;
  unreadCount: number;
  notifications: ThongBaoItem[];
  setActiveScreen: (screen: ScreenId) => void;
  setActivePeriodId: (maDot: string) => void;
  login: (session: UserSession, remember: boolean) => void;
  logout: () => void;
  refreshNotifications: () => Promise<void>;
  defaultScreenForRole: (role: UserSession['vaiTro']) => ScreenId;
}

const STORAGE_KEY = 'hcmue_drl_session';

function isTokenExpired(token?: string | null): boolean {
  if (!token) return true;
  try {
    const parts = token.split('.');
    if (parts.length !== 3) return false;
    const base64 = parts[1].replace(/-/g, '+').replace(/_/g, '/');
    const padded = base64.padEnd(Math.ceil(base64.length / 4) * 4, '=');
    const payload = JSON.parse(atob(padded)) as { exp?: unknown };
    return typeof payload.exp === 'number' && payload.exp * 1000 <= Date.now();
  } catch {
    return false;
  }
}

const AuthContext = createContext<AuthContextValue | null>(null);

function defaultScreenForRole(role: UserSession['vaiTro']): ScreenId {
  switch (role) {
    case 'SinhVien': return '02_SV_TuDanhGia';
    case 'CanSuLop': return '05_BCS_QuanLyPhieuLop';
    case 'CoVanHocTap': return '06_CVHT_DuyetDiemLop';
    case 'ChuyenVienCTHSSV': return '08_CTHSSV_QuanLyDotDanhGia';
  }
}

export const AuthProvider: React.FC<{ children: React.ReactNode }> = ({ children }) => {
  const [user, setUser] = useState<UserSession | null>(() => {
    try {
      const raw = localStorage.getItem(STORAGE_KEY) || sessionStorage.getItem(STORAGE_KEY);
      if (!raw) return null;
      const parsed = JSON.parse(raw) as UserSession;
      if (!parsed?.token || isTokenExpired(parsed.token)) {
        localStorage.removeItem(STORAGE_KEY);
        sessionStorage.removeItem(STORAGE_KEY);
        setApiToken(null);
        return null;
      }
      setApiToken(parsed.token);
      return parsed;
    } catch {
      localStorage.removeItem(STORAGE_KEY);
      sessionStorage.removeItem(STORAGE_KEY);
      setApiToken(null);
      return null;
    }
  });

  const [activeScreen, setActiveScreen] = useState<ScreenId>(() =>
    user ? defaultScreenForRole(user.vaiTro) : '02_SV_TuDanhGia'
  );
  const [activePeriodId, setActivePeriodId] = useState<string>('DOT261');
  const [notifications, setNotifications] = useState<ThongBaoItem[]>([]);

  const refreshNotifications = async () => {
    if (!user?.maSV) {
      setNotifications([]);
      return;
    }
    try {
      const list = await apiRequest<ThongBaoItem[]>('/thong-bao');
      setNotifications(list || []);
    } catch {
      // ignore if offline or DB unconfigured
    }
  };

  useEffect(() => {
    if (user?.token) {
      setApiToken(user.token);
      void refreshNotifications();
    }
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [user?.token, user?.maSV]);

  const login = (session: UserSession, remember: boolean) => {
    setApiToken(session.token);
    setUser(session);
    setActiveScreen(defaultScreenForRole(session.vaiTro));
    localStorage.removeItem(STORAGE_KEY);
    sessionStorage.removeItem(STORAGE_KEY);
    if (remember) {
      localStorage.setItem(STORAGE_KEY, JSON.stringify(session));
    } else {
      sessionStorage.setItem(STORAGE_KEY, JSON.stringify(session));
    }
  };

  const logout = () => {
    setApiToken(null);
    setUser(null);
    setNotifications([]);
    localStorage.removeItem(STORAGE_KEY);
    sessionStorage.removeItem(STORAGE_KEY);
  };

  useEffect(() => {
    setUnauthorizedHandler(() => {
      logout();
    });
    return () => {
      setUnauthorizedHandler(null);
    };
  }, []);

  const unreadCount = notifications.filter((n) => !n.daDoc).length;

  return (
    <AuthContext.Provider
      value={{
        user,
        activeScreen,
        activePeriodId,
        unreadCount,
        notifications,
        setActiveScreen,
        setActivePeriodId,
        login,
        logout,
        refreshNotifications,
        defaultScreenForRole,
      }}
    >
      {children}
    </AuthContext.Provider>
  );
};

// eslint-disable-next-line react-refresh/only-export-components
export function useAuth(): AuthContextValue {
  const ctx = useContext(AuthContext);
  if (!ctx) throw new Error('useAuth must be used inside AuthProvider');
  return ctx;
}

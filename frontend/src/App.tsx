import React, { useRef, useState } from 'react';
import { AppShell } from './components/AppShell';
import { DirtyConfirmDialog } from './components/Dialogs';
import { AuthProvider, useAuth } from './context/AuthContext';
import { BcsClassSheetsScreen } from './screens/BcsClassSheetsScreen';
import { CtssvCriteriaScreen } from './screens/CtssvCriteriaScreen';
import { CtssvPeriodsScreen } from './screens/CtssvPeriodsScreen';
import { CtssvReportsScreen } from './screens/CtssvReportsScreen';
import { CtssvSchoolApprovalScreen } from './screens/CtssvSchoolApprovalScreen';
import { CvhtAppealsScreen } from './screens/CvhtAppealsScreen';
import { CvhtApproveClassScreen } from './screens/CvhtApproveClassScreen';
import { LoginScreen } from './screens/LoginScreen';
import { SvEvidenceScreen } from './screens/SvEvidenceScreen';
import { SvResultAppealScreen } from './screens/SvResultAppealScreen';
import { SvSelfEvaluationScreen } from './screens/SvSelfEvaluationScreen';
import { ScreenId } from './types';

const AppContent: React.FC = () => {
  const { user, activeScreen, setActiveScreen, logout } = useAuth();
  const [evidenceFilterTC, setEvidenceFilterTC] = useState<string | undefined>(undefined);
  const dirtyRef = useRef<{ isDirty: boolean; saveFn: () => Promise<boolean> }>({
    isDirty: false,
    saveFn: async () => true,
  });
  const [pendingNav, setPendingNav] = useState<ScreenId | 'LOGOUT' | null>(null);

  const setDirtyGuard = (isDirty: boolean, saveFn: () => Promise<boolean>) => {
    dirtyRef.current = { isDirty, saveFn };
  };

  const beforeNavigate = (target: ScreenId | 'LOGOUT'): boolean => {
    if (dirtyRef.current.isDirty) {
      setPendingNav(target);
      return false;
    }
    return true;
  };

  const proceedNav = (target: ScreenId | 'LOGOUT') => {
    dirtyRef.current.isDirty = false;
    if (target === 'LOGOUT') logout();
    else setActiveScreen(target);
  };

  if (!user) return <LoginScreen />;

  const renderScreen = () => {
    switch (activeScreen) {
      case '02_SV_TuDanhGia':
        return (
          <SvSelfEvaluationScreen
            setDirtyGuard={setDirtyGuard}
            onOpenEvidence={(maTC) => {
              if (!beforeNavigate('03_SV_QuanLyMinhChung')) return;
              setEvidenceFilterTC(maTC);
              setActiveScreen('03_SV_QuanLyMinhChung');
            }}
          />
        );
      case '03_SV_QuanLyMinhChung':
        return (
          <SvEvidenceScreen
            initialMaTC={evidenceFilterTC}
            onBackToSheet={() => {
              setEvidenceFilterTC(undefined);
              setActiveScreen('02_SV_TuDanhGia');
            }}
          />
        );
      case '04_SV_KetQua_KhieuNai':
        return <SvResultAppealScreen />;
      case '05_BCS_QuanLyPhieuLop':
        return <BcsClassSheetsScreen onGoToApprove={() => setActiveScreen('06_CVHT_DuyetDiemLop')} />;
      case '06_CVHT_DuyetDiemLop':
        return <CvhtApproveClassScreen />;
      case '07_CVHT_XuLyPhucKhao':
        return <CvhtAppealsScreen />;
      case '08_CTHSSV_QuanLyDotDanhGia':
        return <CtssvPeriodsScreen setDirtyGuard={setDirtyGuard} />;
      case '09_CTHSSV_QuanLyTieuChi':
        return <CtssvCriteriaScreen setDirtyGuard={setDirtyGuard} />;
      case '10_CTHSSV_DuyetTongHopTruong':
        return <CtssvSchoolApprovalScreen onGoToReports={() => setActiveScreen('11_CTHSSV_ThongKeBaoCao')} />;
      case '11_CTHSSV_ThongKeBaoCao':
        return <CtssvReportsScreen />;
      default:
        return <SvSelfEvaluationScreen setDirtyGuard={setDirtyGuard} onOpenEvidence={() => setActiveScreen('03_SV_QuanLyMinhChung')} />;
    }
  };

  return (
    <AppShell beforeNavigate={beforeNavigate}>
      {renderScreen()}
      <DirtyConfirmDialog
        open={Boolean(pendingNav)}
        onSave={async () => {
          const target = pendingNav;
          setPendingNav(null);
          const ok = await dirtyRef.current.saveFn();
          if (ok && target) proceedNav(target);
        }}
        onDiscard={() => {
          const target = pendingNav;
          setPendingNav(null);
          if (target) proceedNav(target);
        }}
        onCancel={() => setPendingNav(null)}
      />
    </AppShell>
  );
};

export default function App() {
  return (
    <AuthProvider>
      <AppContent />
    </AuthProvider>
  );
}

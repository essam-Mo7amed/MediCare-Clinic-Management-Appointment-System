import { HashRouter, Navigate, Route, Routes } from 'react-router-dom';
import Review from '@/features/review/Review.jsx';
import LandingScreen from '@/features/landing/LandingScreen.jsx';
import LandingHeader from '@/features/landing/LandingHeader.jsx';
import AuthScreen from '@/features/auth/AuthScreen.jsx';
import DoctorDirectory from '@/features/patient/DoctorDirectory.jsx';
import Shell from '@/components/layout/Shell.jsx';

export default function App() {
  return (
    <HashRouter>
      <Routes>
        <Route path="/review" element={<Review />} />
        <Route path="/" element={<LandingScreen />} />
        <Route path="/access" element={<AuthScreen />} />
        <Route
          path="/directory"
          element={
            <>
              <LandingHeader />
              <main className="container py-4">
                <DoctorDirectory />
              </main>
            </>
          }
        />
        <Route path="/workspace/:roleId/:pageId" element={<Shell />} />
        <Route path="*" element={<Navigate replace to="/" />} />
      </Routes>
    </HashRouter>
  );
}

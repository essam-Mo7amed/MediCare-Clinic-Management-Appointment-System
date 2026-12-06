import { HashRouter, Navigate, Route, Routes } from 'react-router-dom';
import LandingScreen from '@/features/landing/LandingScreen.jsx';
import WorkspaceRoute from '@/app/WorkspaceRoute.jsx';

export default function App() {
  return (
    <HashRouter>
      <Routes>
        <Route path="/" element={<LandingScreen />} />
        <Route path="/workspace/:roleId/:pageId" element={<WorkspaceRoute />} />
        <Route path="*" element={<Navigate replace to="/" />} />
      </Routes>
    </HashRouter>
  );
}

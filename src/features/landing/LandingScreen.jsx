import { useNavigate } from 'react-router-dom';
import { useAuth } from '@/app/AuthProvider.jsx';
import BookingPreview from './BookingPreview.jsx';
import HeroSection from './HeroSection.jsx';
import LandingHeader from './LandingHeader.jsx';
import RoleTiles from './RoleTiles.jsx';
import styles from './LandingScreen.module.css';

export default function LandingScreen() {
  const navigate = useNavigate();
  const { session } = useAuth();

  function openBookingPreview() {
    const preview = document.getElementById('booking-preview-anchor');
    preview?.scrollIntoView({ behavior: 'smooth', block: 'center' });
    preview?.focus({ preventScroll: true });
  }

  function openRoleChooser() {
    document.getElementById('roleTiles')?.scrollIntoView({ behavior: 'smooth', block: 'start' });
  }

  function enterWorkspace(role) {
    if (!session?.roles.includes(role.id)) return navigate('/access');
    navigate(`/workspace/${role.id}/${role.firstPage}`);
  }

  return (
    <div className={styles.page}>
      <LandingHeader />
      <main>
        <HeroSection
          bookingPreview={<BookingPreview />}
          onBookVisit={openBookingPreview}
          onChooseRole={openRoleChooser}
        />
        <RoleTiles onSelectRole={enterWorkspace} />
      </main>
    </div>
  );
}

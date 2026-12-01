import { useEffect, useState } from 'react';
import { Link, NavLink, Outlet, useNavigate } from 'react-router-dom';
import { useAuth } from '@/context/AuthContext';
import { waitlistsApi } from '@/lib/api';

export function Layout() {
  const { user, isAuthenticated, logout } = useAuth();
  const navigate = useNavigate();
  const [notificationCount, setNotificationCount] = useState(0);

  useEffect(() => {
    if (!isAuthenticated) {
      setNotificationCount(0);
      return;
    }

    let cancelled = false;
    const refreshNotifications = () => {
      waitlistsApi
        .getNotifications()
        .then((items) => {
          if (!cancelled) setNotificationCount(items.length);
        })
        .catch(() => {
          // Non-blocking poll
        });
    };

    refreshNotifications();
    const timer = window.setInterval(refreshNotifications, 30000);
    return () => {
      cancelled = true;
      window.clearInterval(timer);
    };
  }, [isAuthenticated]);

  const handleLogout = async () => {
    await logout();
    navigate('/login');
  };

  return (
    <div className="app-shell">
      <header className="site-header">
        <div className="header-inner">
          <Link to="/" className="brand-link">
            <div>
              <div className="brand-title">Medicine Finder</div>
              <div className="brand-subtitle">Trusted Pharmacy &amp; Stock Discovery</div>
            </div>
          </Link>

          <nav className="nav-links" aria-label="Main navigation">
            <NavLink to="/" end className={({ isActive }) => `nav-link${isActive ? ' active' : ''}`}>
              Search
            </NavLink>
            <NavLink to="/medicines" className={({ isActive }) => `nav-link${isActive ? ' active' : ''}`}>
              Medicines
            </NavLink>
            <NavLink to="/pharmacies" className={({ isActive }) => `nav-link${isActive ? ' active' : ''}`}>
              Pharmacies
            </NavLink>

            {isAuthenticated ? (
              <>
                <NavLink to="/reservations" className={({ isActive }) => `nav-link${isActive ? ' active' : ''}`}>
                  Reservations
                </NavLink>
                <NavLink to="/waitlists" className={({ isActive }) => `nav-link${isActive ? ' active' : ''}`}>
                  Waitlist
                  {notificationCount > 0 && (
                    <span className="nav-badge" aria-label={`${notificationCount} waitlist match notifications`}>
                      {notificationCount}
                    </span>
                  )}
                </NavLink>
                <NavLink to="/reports" className={({ isActive }) => `nav-link${isActive ? ' active' : ''}`}>
                  Reports
                </NavLink>
                <NavLink to="/profile" className={({ isActive }) => `nav-link${isActive ? ' active' : ''}`}>
                  {user?.name || user?.username}
                </NavLink>
                <button type="button" className="btn btn-secondary" onClick={handleLogout}>
                  Log Out
                </button>
              </>
            ) : (
              <>
                <NavLink to="/login" className={({ isActive }) => `nav-link${isActive ? ' active' : ''}`}>
                  Log In
                </NavLink>
                <NavLink to="/register" className={({ isActive }) => `nav-link${isActive ? ' active' : ''}`}>
                  Create Account
                </NavLink>
              </>
            )}
          </nav>
        </div>
      </header>

      <main className="main-content">
        <Outlet />
      </main>

      <footer className="site-footer">
        <p className="footer-note">
          Prices and availability come from external sources, so please confirm with the pharmacy.
        </p>
      </footer>
    </div>
  );
}

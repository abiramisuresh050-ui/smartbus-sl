import React from 'react';
import { BrowserRouter, Routes, Route, Navigate } from 'react-router-dom';
import { AuthProvider } from './contexts/AuthContext';
import { DriverAuthProvider } from './contexts/DriverAuthContext';
import { PassengerAuthProvider } from './contexts/PassengerAuthContext';
import ProtectedRoute from './components/ProtectedRoute';
import DriverProtectedRoute from './components/DriverProtectedRoute';
import PassengerProtectedRoute from './components/PassengerProtectedRoute';
import OfflineBanner from './components/OfflineBanner';
import AdminLayout from './layouts/AdminLayout';
import DriverLayout from './layouts/DriverLayout';
import PassengerLayout from './layouts/PassengerLayout';
import PublicLayout from './layouts/PublicLayout';
import PublicRoutesPage from './pages/public/PublicRoutesPage';
import HowItWorksPage from './pages/public/HowItWorksPage';
import FaqPage from './pages/public/FaqPage';
import AboutPage from './pages/public/AboutPage';
import ReviewsPage from './pages/public/ReviewsPage';
import { TermsPage, PrivacyPage } from './pages/public/LegalPages';
import AdminLoginPage from './pages/admin/AdminLoginPage';
import AdminProfilePage from './pages/admin/AdminProfilePage';
import AdminDashboardPage from './pages/admin/AdminDashboardPage';
import AdminDriversPage from './pages/admin/AdminDriversPage';
import AdminPassengersPage from './pages/admin/AdminPassengersPage';
import AdminBusesPage from './pages/admin/AdminBusesPage';
import AdminRoutesPage from './pages/admin/AdminRoutesPage';
import AdminSchedulesPage from './pages/admin/AdminSchedulesPage';
import AdminTrackingPage from './pages/admin/AdminTrackingPage';
import AdminAnalyticsPage from './pages/admin/AdminAnalyticsPage';
import AdminIncidentsPage from './pages/admin/AdminIncidentsPage';
import AdminRosterPage from './pages/admin/AdminRosterPage';
import DriverLoginPage from './pages/driver/DriverLoginPage';
import DriverDashboardPage from './pages/driver/DriverDashboardPage';
import DriverValidatorPage from './pages/driver/DriverValidatorPage';
import DriverProfilePage from './pages/driver/DriverProfilePage';
import PassengerHomePage from './pages/PassengerHomePage';
import PassengerRegisterPage from './pages/passenger/PassengerRegisterPage';
import PassengerLoginPage from './pages/passenger/PassengerLoginPage';
import PassengerDashboardPage from './pages/passenger/PassengerDashboardPage';
import PassengerTicketsPage from './pages/passenger/PassengerTicketsPage';
import PassengerProfilePage from './pages/passenger/PassengerProfilePage';

export default function App() {
  return (
    <BrowserRouter>
      <OfflineBanner />
      <AuthProvider>
        <DriverAuthProvider>
          <PassengerAuthProvider>
            <Routes>
              {/* ============================================================== */}
              {/* Public Passenger / Customer Routes                             */}
              {/* ============================================================== */}
              <Route element={<PublicLayout />}>
                <Route path="/" element={<PassengerHomePage />} />
                <Route path="/routes" element={<PublicRoutesPage />} />
                <Route path="/how-it-works" element={<HowItWorksPage />} />
                <Route path="/about" element={<AboutPage />} />
                <Route path="/reviews" element={<ReviewsPage />} />
                <Route path="/faq" element={<FaqPage />} />
                <Route path="/terms" element={<TermsPage />} />
                <Route path="/privacy" element={<PrivacyPage />} />
              </Route>
              <Route path="/login" element={<PassengerLoginPage />} />
              <Route path="/passenger/login" element={<PassengerLoginPage />} />
              <Route path="/register" element={<PassengerRegisterPage />} />
              <Route path="/passenger/register" element={<PassengerRegisterPage />} />

              {/* Protected Passenger Dashboard & Commuter Portal Area */}
              <Route path="/dashboard" element={<Navigate to="/passenger/dashboard" replace />} />
              <Route path="/passenger" element={<PassengerProtectedRoute />}>
                <Route element={<PassengerLayout />}>
                  <Route index element={<Navigate to="/passenger/dashboard" replace />} />
                  <Route path="dashboard" element={<PassengerDashboardPage />} />
                  <Route path="tickets" element={<PassengerTicketsPage />} />
                  <Route path="profile" element={<PassengerProfilePage />} />
                </Route>
              </Route>

              {/* ============================================================== */}
              {/* Admin Area                                                     */}
              {/* ============================================================== */}
              <Route path="/admin/login" element={<AdminLoginPage />} />
              <Route path="/admin" element={<ProtectedRoute />}>
                <Route element={<AdminLayout />}>
                  <Route index element={<Navigate to="/admin/dashboard" replace />} />
                  <Route path="dashboard" element={<AdminDashboardPage />} />
                  <Route path="drivers" element={<AdminDriversPage />} />
                  <Route path="passengers" element={<AdminPassengersPage />} />
                  <Route path="buses" element={<AdminBusesPage />} />
                  <Route path="fleet" element={<AdminBusesPage />} />
                  <Route path="tracking" element={<AdminTrackingPage />} />
                  <Route path="routes" element={<AdminRoutesPage />} />
                  <Route path="schedules" element={<AdminSchedulesPage />} />
                  <Route path="roster" element={<AdminRosterPage />} />
                  <Route path="analytics" element={<AdminAnalyticsPage />} />
                  <Route path="incidents" element={<AdminIncidentsPage />} />
                  <Route path="profile" element={<AdminProfilePage />} />
                  <Route path="telemetry" element={<AdminDashboardPage />} />
                </Route>
              </Route>

              {/* ============================================================== */}
              {/* Driver Cockpit Area                                            */}
              {/* ============================================================== */}
              <Route path="/driver/login" element={<DriverLoginPage />} />
              <Route path="/driver" element={<DriverProtectedRoute />}>
                <Route element={<DriverLayout />}>
                  <Route index element={<Navigate to="/driver/dashboard" replace />} />
                  <Route path="dashboard" element={<DriverDashboardPage />} />
                  <Route path="validate" element={<DriverValidatorPage />} />
                  <Route path="profile" element={<DriverProfilePage />} />
                </Route>
              </Route>

              {/* Catch-all redirect to passenger homepage */}
              <Route path="*" element={<Navigate to="/" replace />} />
            </Routes>
          </PassengerAuthProvider>
        </DriverAuthProvider>
      </AuthProvider>
    </BrowserRouter>
  );
}

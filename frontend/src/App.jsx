import { BrowserRouter, Routes, Route } from 'react-router-dom';
import { QueryClient, QueryClientProvider } from '@tanstack/react-query';
import { AuthProvider } from './context/AuthContext';
import { LanguageProvider } from './context/LanguageContext';
import ProtectedRoute from './routes/ProtectedRoute';
import MainLayout from './layouts/MainLayout';
import Login from './pages/Login';
import ForgotPassword from './pages/ForgotPassword';
import ResetPassword from './pages/ResetPassword';
import Dashboard from './pages/Dashboard';
import Customers from './pages/Customers';
import Products from './pages/Products';
import Categories from './pages/Categories';
import Brands from './pages/Brands';
import Suppliers from './pages/Suppliers';
import Inventory from './pages/Inventory';
import Purchases from './pages/Purchases';
import Sales from './pages/Sales';
import POS from './pages/POS';
import Payments from './pages/Payments';
import Expenses from './pages/Expenses';
import Returns from './pages/Returns';
import Reports from './pages/Reports';
import Notifications from './pages/Notifications';
import AuditLogs from './pages/AuditLogs';
import Accounting from './pages/Accounting';
import Users from './pages/Users';
import Settings from './pages/Settings';
import Business from './pages/Business';
import Branches from './pages/Branches';
import ChangePassword from './pages/ChangePassword';
import NotFound from './pages/NotFound';
import Unauthorized from './pages/Unauthorized';
import CustomerDetails from './pages/CustomerDetails';
import SupplierDetails from './pages/SupplierDetails';
import PurchaseDetails from './pages/PurchaseDetails';
import SalesInvoice from './pages/SalesInvoice';

const qc = new QueryClient();

export default function App() {
  return (
    <QueryClientProvider client={qc}>
      <LanguageProvider>
      <AuthProvider>
        <BrowserRouter>
          <Routes>
            <Route path="/login" element={<Login />} />
            <Route path="/forgot-password" element={<ForgotPassword />} />
            <Route path="/reset-password" element={<ResetPassword />} />
            <Route path="/unauthorized" element={<Unauthorized />} />
            <Route element={<ProtectedRoute />}>
              <Route element={<MainLayout />}>
                <Route path="/" element={<Dashboard />} />
                <Route path="/customers" element={<Customers />} />
                <Route path="/customers/:id" element={<CustomerDetails />} />
                <Route path="/products" element={<Products />} />
                <Route path="/categories" element={<Categories />} />
                <Route path="/brands" element={<Brands />} />
                <Route path="/suppliers" element={<Suppliers />} />
                <Route path="/suppliers/:id" element={<SupplierDetails />} />
                <Route path="/inventory" element={<Inventory />} />
                <Route path="/purchases" element={<Purchases />} />
                <Route path="/purchases/:id" element={<PurchaseDetails />} />
                <Route path="/sales" element={<Sales />} />
                <Route path="/sales/:id/invoice" element={<SalesInvoice />} />
                <Route path="/pos" element={<POS />} />
                <Route path="/payments" element={<Payments />} />
                <Route path="/expenses" element={<Expenses />} />
                <Route path="/returns" element={<Returns />} />
                <Route path="/reports" element={<Reports />} />
                <Route path="/notifications" element={<Notifications />} />
                <Route path="/audit-logs" element={<AuditLogs />} />
                <Route path="/accounting" element={<Accounting />} />
                <Route path="/users" element={<ProtectedRoute roles={['SuperAdmin']} />}>
                  <Route index element={<Users />} />
                </Route>
                <Route path="/settings" element={<Settings />} />
                <Route path="/business" element={<Business />} />
                <Route path="/branches" element={<Branches />} />
                <Route path="/change-password" element={<ChangePassword />} />
              </Route>
            </Route>
            <Route path="*" element={<NotFound />} />
          </Routes>
        </BrowserRouter>
      </AuthProvider>
      </LanguageProvider>
    </QueryClientProvider>
  );
}

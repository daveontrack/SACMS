import { useEffect } from 'react';
import { BrowserRouter, Routes, Route, useNavigate } from 'react-router-dom';
import { QueryClient, QueryClientProvider } from '@tanstack/react-query';
import { AuthProvider } from './context/AuthContext';
import { LanguageProvider } from './context/LanguageContext';
import ProtectedRoute from './routes/ProtectedRoute';
import MainLayout from './layouts/MainLayout';
import { onAccessDenied } from './services/api';
import Login from './pages/Login';
import Register from './pages/Register';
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
import SaleDetails from './pages/SaleDetails';
import ProductDetails from './pages/ProductDetails';
import BranchDetails from './pages/BranchDetails';
import ExpenseDetails from './pages/ExpenseDetails';
import UserDetails from './pages/UserDetails';
import LowStock from './pages/LowStock';
import InventoryTransactions from './pages/InventoryTransactions';
import InventoryValuation from './pages/InventoryValuation';

const qc = new QueryClient();

// Shows a clear access-denied page for 403 responses without ending the session.
function AccessDeniedListener() {
  const navigate = useNavigate();
  useEffect(() => {
    return onAccessDenied((msg) => {
      navigate(`/unauthorized?m=${encodeURIComponent(msg)}`, { replace: true });
    });
  }, [navigate]);
  return null;
}

export default function App() {
  return (
    <QueryClientProvider client={qc}>
      <LanguageProvider>
      <AuthProvider>
        <BrowserRouter>
          <AccessDeniedListener />
          <Routes>
            <Route path="/login" element={<Login />} />
            <Route path="/register" element={<Register />} />
            <Route path="/forgot-password" element={<ForgotPassword />} />
            <Route path="/reset-password" element={<ResetPassword />} />
            <Route path="/unauthorized" element={<Unauthorized />} />
            <Route element={<ProtectedRoute />}>
              <Route element={<MainLayout />}>
                <Route path="/" element={<Dashboard />} />
                <Route path="/customers" element={<Customers />} />
                <Route path="/customers/:id" element={<CustomerDetails />} />
                <Route path="/products" element={<Products />} />
                <Route path="/products/:id" element={<ProductDetails />} />
                <Route path="/categories" element={<Categories />} />
                <Route path="/brands" element={<Brands />} />
                <Route path="/suppliers" element={<Suppliers />} />
                <Route path="/suppliers/:id" element={<SupplierDetails />} />
                <Route path="/inventory" element={<Inventory />} />
                <Route path="/inventory/low-stock" element={<LowStock />} />
                <Route path="/inventory/transactions" element={<InventoryTransactions />} />
                <Route path="/inventory/valuation" element={<InventoryValuation />} />
                <Route path="/purchases" element={<Purchases />} />
                <Route path="/purchases/:id" element={<PurchaseDetails />} />
                <Route path="/sales" element={<Sales />} />
                <Route path="/sales/:id/invoice" element={<SalesInvoice />} />
                <Route path="/sales/:id" element={<SaleDetails />} />
                <Route path="/pos" element={<POS />} />
                <Route path="/payments" element={<Payments />} />
                <Route path="/expenses" element={<Expenses />} />
                <Route path="/expenses/:id" element={<ExpenseDetails />} />
                <Route path="/returns" element={<Returns />} />
                <Route path="/reports" element={<ProtectedRoute roles={['SuperAdmin','BusinessOwner','Manager','SalesManager','Accountant']} />}>
                  <Route index element={<Reports />} />
                </Route>
                <Route path="/notifications" element={<Notifications />} />
                <Route path="/audit-logs" element={<ProtectedRoute roles={['SuperAdmin','BusinessOwner','Accountant','Manager']} />}>
                  <Route index element={<AuditLogs />} />
                </Route>
                <Route path="/accounting" element={<ProtectedRoute roles={['SuperAdmin','BusinessOwner','Accountant']} />}>
                  <Route index element={<Accounting />} />
                </Route>
                <Route path="/users" element={<ProtectedRoute roles={['SuperAdmin']} />}>
                  <Route index element={<Users />} />
                </Route>
                <Route path="/users/:id" element={<ProtectedRoute roles={['SuperAdmin']} />}>
                  <Route index element={<UserDetails />} />
                </Route>
                <Route path="/settings" element={<Settings />} />
                <Route path="/business" element={<Business />} />
                <Route path="/branches" element={<Branches />} />
                <Route path="/branches/:id" element={<BranchDetails />} />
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

import { NavLink, Outlet, useNavigate } from 'react-router-dom';
import { useAuth } from '../context/AuthContext';
import { useLang } from '../context/LanguageContext';
import { LayoutDashboard, Users, Package, ShoppingCart, Truck, CreditCard, Receipt, BarChart3, Settings, LogOut, Menu, Bell, BookOpen, ClipboardList } from 'lucide-react';
import { useState } from 'react';
import { useQuery } from '@tanstack/react-query';
import api from '../services/api';

const navItems = [
  { to: '/', label: 'Dashboard', icon: LayoutDashboard, roles: null },
  { to: '/customers', label: 'Customers', icon: Users, roles: null },
  { to: '/products', label: 'Products', icon: Package, roles: null },
  { to: '/categories', label: 'Categories', icon: Package, roles: ['SuperAdmin','BusinessOwner','Manager'] },
  { to: '/brands', label: 'Brands', icon: Package, roles: ['SuperAdmin','BusinessOwner','Manager'] },
  { to: '/pos', label: 'POS', icon: ShoppingCart, roles: ['SuperAdmin','BusinessOwner','Manager','SalesManager','Salesperson','Accountant'] },
  { to: '/sales', label: 'Sales', icon: Receipt, roles: null },
  { to: '/inventory', label: 'Inventory', icon: Package, roles: ['SuperAdmin','BusinessOwner','Manager'] },
  { to: '/suppliers', label: 'Suppliers', icon: Truck, roles: ['SuperAdmin','BusinessOwner','Manager'] },
  { to: '/purchases', label: 'Purchases', icon: Truck, roles: ['SuperAdmin','BusinessOwner','Manager'] },
  { to: '/payments', label: 'Payments', icon: CreditCard, roles: null },
  { to: '/expenses', label: 'Expenses', icon: CreditCard, roles: ['SuperAdmin','BusinessOwner','Manager','Accountant'] },
  { to: '/returns', label: 'Returns', icon: Receipt, roles: null },
  { to: '/accounting', label: 'Accounting', icon: BookOpen, roles: ['SuperAdmin','BusinessOwner','Accountant'] },
  { to: '/reports', label: 'Reports', icon: BarChart3, roles: ['SuperAdmin','BusinessOwner','Manager','SalesManager','Accountant'] },
  { to: '/notifications', label: 'Notifications', icon: Bell, roles: null },
  { to: '/audit-logs', label: 'Audit Logs', icon: ClipboardList, roles: ['SuperAdmin','BusinessOwner','Accountant','Manager'] },
  { to: '/users', label: 'Users', icon: Users, roles: ['SuperAdmin'] },
  { to: '/settings', label: 'Settings', icon: Settings, roles: ['SuperAdmin','BusinessOwner'] },
  { to: '/business', label: 'Business', icon: Settings, roles: ['SuperAdmin','BusinessOwner'] },
  { to: '/branches', label: 'Branches', icon: Settings, roles: ['SuperAdmin','BusinessOwner','Manager'] },
];

export default function MainLayout() {
  const { user, logout, hasRole } = useAuth();
  const { lang, setLanguage } = useLang();
  const navigate = useNavigate();
  const [open, setOpen] = useState(true);
  const [showNotif, setShowNotif] = useState(false);
  const { data: unread } = useQuery({ queryKey: ['notif-unread'], queryFn: async () => (await api.get('/notifications/unread-count')).data, refetchInterval: 30000 });

  const handleLogout = async () => { await logout(); navigate('/login'); };

  return (
    <div className="flex min-h-screen bg-[#F7F9F6]">
      <aside className={`${open ? 'w-64' : 'w-16'} bg-[#173D2A] text-white transition-all duration-200 flex flex-col`}>
        <div className="p-4 flex items-center justify-between">
          <span className={`font-bold text-lg ${!open && 'hidden'}`}>SCMS</span>
          <button onClick={() => setOpen(!open)} className="text-white"><Menu size={20} /></button>
        </div>
        <nav className="flex-1 px-2 space-y-1">
          {navItems.map(item => {
            if (item.roles && !item.roles.some(r => user?.roles?.includes(r))) return null;
            const Icon = item.icon;
            return (
              <NavLink key={item.to} to={item.to} end={item.to === '/'}
                className={({ isActive }) => `flex items-center gap-3 px-3 py-2 rounded-md text-sm ${isActive ? 'bg-[#2E7D32]' : 'hover:bg-[#2E7D32]/60'}`}>
                <Icon size={18} />
                {open && <span>{item.label}</span>}
              </NavLink>
            );
          })}
        </nav>
        <div className="p-4 border-t border-white/10">
          <button onClick={handleLogout} className="flex items-center gap-3 text-sm hover:text-red-300">
            <LogOut size={18} /> {open && 'Logout'}
          </button>
        </div>
      </aside>
      <div className="flex-1 flex flex-col">
        <header className="bg-white shadow-sm px-6 py-3 flex items-center justify-between relative">
          <h1 className="text-lg font-semibold text-[#173D2A]">Ethiopia SCMS</h1>
          <div className="flex items-center gap-3">
            <button onClick={() => setShowNotif(!showNotif)} className="relative p-2"><Bell size={20} />{unread > 0 && <span className="absolute top-0 right-0 bg-red-500 text-white text-xs rounded-full w-4 h-4 flex items-center justify-center">{unread}</span>}</button>
            {showNotif && <div className="absolute right-6 top-12 bg-white shadow-lg rounded p-3 w-80 z-50"><div className="text-sm">Notifications (unread: {unread ?? 0})</div></div>}
            <select value={lang} onChange={e => setLanguage(e.target.value)} className="border rounded px-2 py-1 text-sm">
              <option value="en">English</option>
              <option value="am">አማርኛ</option>
            </select>
            <div className="text-sm text-gray-600">{user?.fullName} <span className="text-xs text-gray-400">({user?.roles?.join(', ')})</span></div>
          </div>
        </header>
        <main className="flex-1 p-6 overflow-auto">
          <Outlet />
        </main>
      </div>
    </div>
  );
}

import { useQuery } from '@tanstack/react-query';
import api from '../services/api';
import { Card, CardContent, CardHeader, CardTitle } from '../components/ui/Card';
import { LineChart, Line, BarChart, Bar, PieChart, Pie, Cell, XAxis, YAxis, CartesianGrid, Tooltip, Legend, ResponsiveContainer } from 'recharts';

const COLORS = ['#173D2A', '#2E7D32', '#4CAF50', '#81C784', '#A5D6A7'];

export default function Dashboard() {
  const { data: summary } = useQuery({ queryKey: ['dashboard-summary'], queryFn: async () => (await api.get('/dashboard/summary')).data });
  const { data: monthly } = useQuery({ queryKey: ['monthly-sales'], queryFn: async () => (await api.get('/dashboard/sales/monthly')).data });
  const { data: topProducts } = useQuery({ queryKey: ['top-products'], queryFn: async () => (await api.get('/dashboard/top-products')).data });
  const { data: byCategory } = useQuery({ queryKey: ['by-category'], queryFn: async () => (await api.get('/dashboard/sales/by-category')).data });
  const { data: payMethods } = useQuery({ queryKey: ['pay-methods'], queryFn: async () => (await api.get('/dashboard/payments/methods')).data });

  const fmt = (n) => new Intl.NumberFormat('en-ET', { minimumFractionDigits: 2 }).format(n || 0) + ' ብር';

  const cards = [
    { title: "Total Sales", value: fmt(summary?.totalSales) },
    { title: "Today's Sales", value: fmt(summary?.todaySales) },
    { title: "Monthly Sales", value: fmt(summary?.monthlySales) },
    { title: "Annual Sales", value: fmt(summary?.annualSales) },
    { title: "Total Revenue", value: fmt(summary?.totalRevenue) },
    { title: "Gross Profit", value: fmt(summary?.estimatedGrossProfit) },
    { title: "Total Customers", value: summary?.totalCustomers ?? 0 },
    { title: "Total Products", value: summary?.totalProducts ?? 0 },
    { title: "Outstanding Balances", value: fmt(summary?.outstandingBalances) },
    { title: "Total Expenses", value: fmt(summary?.totalExpenses) },
    { title: "Low Stock", value: summary?.lowStockCount ?? 0 },
    { title: "Recent Sales (7d)", value: summary?.recentSalesCount ?? 0 },
  ];

  return (
    <div className="space-y-6">
      <h2 className="text-2xl font-bold text-[#173D2A]">Dashboard</h2>
      <div className="grid grid-cols-2 md:grid-cols-3 lg:grid-cols-4 gap-4">
        {cards.map(c => (
          <Card key={c.title}>
            <CardHeader><CardTitle className="text-sm text-gray-500">{c.title}</CardTitle></CardHeader>
            <CardContent><div className="text-xl font-bold text-[#173D2A]">{c.value}</div></CardContent>
          </Card>
        ))}
      </div>
      <div className="grid grid-cols-1 lg:grid-cols-2 gap-6">
        <Card>
          <CardHeader><CardTitle>Monthly Sales</CardTitle></CardHeader>
          <CardContent>
            <ResponsiveContainer width="100%" height={300}>
              <BarChart data={monthly?.points || []}>
                <CartesianGrid strokeDasharray="3 3" />
                <XAxis dataKey="label" />
                <YAxis />
                <Tooltip />
                <Bar dataKey="value" fill="#2E7D32" />
              </BarChart>
            </ResponsiveContainer>
          </CardContent>
        </Card>
        <Card>
          <CardHeader><CardTitle>Sales by Category</CardTitle></CardHeader>
          <CardContent>
            <ResponsiveContainer width="100%" height={300}>
              <PieChart>
                <Pie data={byCategory || []} dataKey="amount" nameKey="category" cx="50%" cy="50%" outerRadius={100} label>
                  {(byCategory || []).map((_, i) => <Cell key={i} fill={COLORS[i % COLORS.length]} />)}
                </Pie>
                <Tooltip />
              </PieChart>
            </ResponsiveContainer>
          </CardContent>
        </Card>
        <Card>
          <CardHeader><CardTitle>Top Products</CardTitle></CardHeader>
          <CardContent>
            <ResponsiveContainer width="100%" height={300}>
              <BarChart data={topProducts || []} layout="vertical">
                <CartesianGrid strokeDasharray="3 3" />
                <XAxis type="number" />
                <YAxis dataKey="name" type="category" width={120} />
                <Tooltip />
                <Bar dataKey="revenue" fill="#173D2A" />
              </BarChart>
            </ResponsiveContainer>
          </CardContent>
        </Card>
        <Card>
          <CardHeader><CardTitle>Payment Methods</CardTitle></CardHeader>
          <CardContent>
            <ResponsiveContainer width="100%" height={300}>
              <PieChart>
                <Pie data={payMethods || []} dataKey="amount" nameKey="method" cx="50%" cy="50%" outerRadius={100} label>
                  {(payMethods || []).map((_, i) => <Cell key={i} fill={COLORS[i % COLORS.length]} />)}
                </Pie>
                <Tooltip />
              </PieChart>
            </ResponsiveContainer>
          </CardContent>
        </Card>
      </div>
    </div>
  );
}

import { useState } from 'react';
import { useQuery } from '@tanstack/react-query';
import { BarChart, Bar, XAxis, YAxis, Tooltip, ResponsiveContainer, LineChart, Line, PieChart, Pie, Cell } from 'recharts';
import api from '../services/api';
import { Card, CardContent } from '../components/ui/Card';
import Button from '../components/ui/Button';

export default function Reports() {
  const [from, setFrom] = useState('');
  const [to, setTo] = useState('');
  const [branchId, setBranchId] = useState('');
  const [period, setPeriod] = useState('month');

  const params = { from: from || undefined, to: to || undefined, branchId: branchId || undefined };
  const { data: dash } = useQuery({ queryKey: ['report-dashboard', from, to, branchId], queryFn: async () => (await api.get('/reports/dashboard', { params })).data });
  const { data: byBranch } = useQuery({ queryKey: ['report-sales-branch'], queryFn: async () => (await api.get('/reports/sales/by-branch')).data });
  const { data: expSummary } = useQuery({ queryKey: ['report-expense-summary'], queryFn: async () => (await api.get('/reports/expenses/summary')).data });
  const { data: invVal } = useQuery({ queryKey: ['report-inventory-valuation'], queryFn: async () => (await api.get('/reports/inventory/valuation')).data });
  const { data: summary } = useQuery({ queryKey: ['report-sales-summary', period, from, to, branchId], queryFn: async () => (await api.get('/reports/sales/summary', { params: { period, ...params } })).data });

  const exportCsv = () => {
    const q = new URLSearchParams(params).toString();
    window.open(`/api/v1/reports/sales/export/csv?${q}`, '_blank');
  };

  return (
    <div className="space-y-4">
      <h2 className="text-2xl font-bold text-[#173D2A]">Reports</h2>
      <Card><CardContent className="flex flex-wrap gap-3 items-end">
        <select value={period} onChange={e => setPeriod(e.target.value)} className="border rounded px-3 py-2">
          <option value="day">Daily</option>
          <option value="week">Weekly</option>
          <option value="month">Monthly</option>
          <option value="year">Yearly</option>
        </select>
        <input type="date" value={from} onChange={e => setFrom(e.target.value)} className="border rounded px-3 py-2" />
        <input type="date" value={to} onChange={e => setTo(e.target.value)} className="border rounded px-3 py-2" />
        <input placeholder="Branch ID (optional)" value={branchId} onChange={e => setBranchId(e.target.value)} className="border rounded px-3 py-2" />
        <Button onClick={exportCsv} variant="secondary">Export CSV</Button>
      </CardContent></Card>
      <div className="grid grid-cols-1 md:grid-cols-5 gap-4">
        <Card><CardContent><div className="text-sm text-gray-500">Total Sales</div><div className="text-2xl font-bold">{dash?.totalSales ?? 0}</div></CardContent></Card>
        <Card><CardContent><div className="text-sm text-gray-500">Total Expenses</div><div className="text-2xl font-bold">{dash?.totalExpenses ?? 0}</div></CardContent></Card>
        <Card><CardContent><div className="text-sm text-gray-500">Low Stock</div><div className="text-2xl font-bold">{dash?.lowStock ?? 0}</div></CardContent></Card>
        <Card><CardContent><div className="text-sm text-gray-500">Customers</div><div className="text-2xl font-bold">{dash?.customers ?? 0}</div></CardContent></Card>
        <Card><CardContent><div className="text-sm text-gray-500">Inventory Valuation</div><div className="text-2xl font-bold">{invVal?.total ?? 0}</div></CardContent></Card>
      </div>
      <Card><CardContent>
        <h3 className="font-semibold mb-2">Sales Trend</h3>
        <div style={{ width: '100%', height: 300 }}>
          <ResponsiveContainer>
            <LineChart data={summary || []}>
              <XAxis dataKey="Period" />
              <YAxis />
              <Tooltip />
              <Line dataKey="Total" stroke="#173D2A" />
            </LineChart>
          </ResponsiveContainer>
        </div>
      </CardContent></Card>
      <Card><CardContent>
        <h3 className="font-semibold mb-2">Sales by Branch</h3>
        <div style={{ width: '100%', height: 300 }}>
          <ResponsiveContainer>
            <BarChart data={byBranch || []}>
              <XAxis dataKey="BranchId" />
              <YAxis />
              <Tooltip />
              <Bar dataKey="Total" fill="#173D2A" />
            </BarChart>
          </ResponsiveContainer>
        </div>
      </CardContent></Card>
      <Card><CardContent>
        <h3 className="font-semibold mb-2">Expenses by Category</h3>
        <div style={{ width: '100%', height: 300 }}>
          <ResponsiveContainer>
            <PieChart>
              <Pie data={expSummary || []} dataKey="Total" nameKey="Category" cx="50%" cy="50%" outerRadius={100}>
                {(expSummary || []).map((_, i) => <Cell key={i} fill={['#173D2A','#2E7D32','#43A047','#66BB6A','#81C784'][i % 5]} />)}
              </Pie>
              <Tooltip />
            </PieChart>
          </ResponsiveContainer>
        </div>
      </CardContent></Card>
    </div>
  );
}
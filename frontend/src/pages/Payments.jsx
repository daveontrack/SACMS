import { useState } from 'react';
import { useQuery, useMutation, useQueryClient } from '@tanstack/react-query';
import api from '../services/api';
import { Card, CardContent } from '../components/ui/Card';
import Button from '../components/ui/Button';

export default function Payments() {
  const qc = useQueryClient();
  const { data } = useQuery({ queryKey: ['payments'], queryFn: async () => (await api.get('/payments', { params: { pageSize: 50 } })).data });
  const [form, setForm] = useState({ customerId: '', amount: '', method: 0, type: 0 });
  const create = useMutation({
    mutationFn: (d) => api.post('/payments', d),
    onSuccess: () => { qc.invalidateQueries({ queryKey: ['payments'] }); setForm({ customerId: '', amount: '', method: 0, type: 0 }); },
    onError: (e) => alert(e.response?.data?.message || 'Failed'),
  });
  const items = data?.items || [];
  return (
    <div className="space-y-4">
      <h2 className="text-2xl font-bold text-[#173D2A]">Payments</h2>
      <Card><CardContent>
        <form onSubmit={e => { e.preventDefault(); create.mutate({ ...form, amount: Number(form.amount), method: Number(form.method), type: Number(form.type), customerId: form.customerId || null }); }} className="grid grid-cols-1 md:grid-cols-5 gap-3">
          <input placeholder="Customer ID" value={form.customerId} onChange={e => setForm({ ...form, customerId: e.target.value })} className="border rounded px-3 py-2" />
          <input type="number" step="0.01" placeholder="Amount" value={form.amount} onChange={e => setForm({ ...form, amount: e.target.value })} className="border rounded px-3 py-2" />
          <select value={form.method} onChange={e => setForm({ ...form, method: e.target.value })} className="border rounded px-3 py-2">
            <option value={0}>Cash</option><option value={1}>Bank Transfer</option><option value={2}>CBE Birr</option><option value={3}>Telebirr</option><option value={4}>Credit</option>
          </select>
          <select value={form.type} onChange={e => setForm({ ...form, type: e.target.value })} className="border rounded px-3 py-2">
            <option value={0}>Customer Payment</option><option value={1}>Supplier Payment</option>
          </select>
          <Button type="submit">Record</Button>
        </form>
      </CardContent></Card>
      <Card><CardContent className="p-0">
        <table className="w-full text-sm">
          <thead className="bg-gray-50"><tr><th className="text-left p-3">Number</th><th className="text-left p-3">Customer</th><th className="text-left p-3">Amount</th><th className="text-left p-3">Method</th><th className="text-left p-3">Date</th></tr></thead>
          <tbody>{items.map(p => (
            <tr key={p.id} className="border-t">
              <td className="p-3">{p.paymentNumber}</td><td className="p-3">{p.customerName || '-'}</td><td className="p-3">{p.amount}</td><td className="p-3">{p.method}</td><td className="p-3">{new Date(p.paymentDate).toLocaleString()}</td>
            </tr>
          ))}</tbody>
        </table>
      </CardContent></Card>
    </div>
  );
}

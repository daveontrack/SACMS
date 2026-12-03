import { useState } from 'react';
import { Link } from 'react-router-dom';
import { useQuery, useMutation, useQueryClient } from '@tanstack/react-query';
import api from '../services/api';
import { Card, CardContent } from '../components/ui/Card';
import Button from '../components/ui/Button';

const STATUS = ['Draft', 'Pending', 'Approved', 'Rejected', 'Paid', 'Cancelled'];

export default function Expenses() {
  const qc = useQueryClient();
  const { data } = useQuery({ queryKey: ['expenses'], queryFn: async () => (await api.get('/expenses', { params: { pageSize: 50 } })).data });
  const { data: stats } = useQuery({ queryKey: ['expense-stats'], queryFn: async () => (await api.get('/expenses/statistics')).data });
  const { data: categories } = useQuery({ queryKey: ['expense-cats'], queryFn: async () => (await api.get('/expenses/categories')).data });

  const [form, setForm] = useState({ title: '', category: 7, amount: '', description: '', branchId: '' });
  const [payId, setPayId] = useState(null);
  const [payAmt, setPayAmt] = useState('');

  const create = useMutation({ mutationFn: (d) => api.post('/expenses', d), onSuccess: () => { qc.invalidateQueries({ queryKey: ['expenses'] }); } });
  const submit = useMutation({ mutationFn: (id) => api.post(`/expenses/${id}/submit`), onSuccess: () => qc.invalidateQueries({ queryKey: ['expenses'] }) });
  const approve = useMutation({ mutationFn: (id) => api.post(`/expenses/${id}/approve`), onSuccess: () => qc.invalidateQueries({ queryKey: ['expenses'] }) });
  const reject = useMutation({ mutationFn: ({ id, reason }) => api.post(`/expenses/${id}/reject`, JSON.stringify(reason), { headers: { 'Content-Type': 'application/json' } }), onSuccess: () => qc.invalidateQueries({ queryKey: ['expenses'] }) });
  const pay = useMutation({ mutationFn: ({ id, amount }) => api.post(`/expenses/${id}/pay`, { amount: Number(amount), method: 0 }), onSuccess: () => { qc.invalidateQueries({ queryKey: ['expenses'] }); setPayId(null); setPayAmt(''); } });
  const cancel = useMutation({ mutationFn: (id) => api.post(`/expenses/${id}/cancel`), onSuccess: () => qc.invalidateQueries({ queryKey: ['expenses'] }) });
  const del = useMutation({ mutationFn: (id) => api.delete(`/expenses/${id}`), onSuccess: () => qc.invalidateQueries({ queryKey: ['expenses'] }) });
  const upload = useMutation({ mutationFn: ({ id, file }) => { const fd = new FormData(); fd.append('uploadedFile', file); return api.post(`/expenses/${id}/receipt`, fd, { headers: { 'Content-Type': 'multipart/form-data' } }); }, onSuccess: () => qc.invalidateQueries({ queryKey: ['expenses'] }) });
  const createCat = useMutation({ mutationFn: (name) => api.post('/expenses/categories', { name }), onSuccess: () => qc.invalidateQueries({ queryKey: ['expense-cats'] }) });
  const updCat = useMutation({ mutationFn: ({ id, name }) => api.put(`/expenses/categories/${id}`, { name, isActive: true }), onSuccess: () => qc.invalidateQueries({ queryKey: ['expense-cats'] }) });
  const delCat = useMutation({ mutationFn: (id) => api.delete(`/expenses/categories/${id}`), onSuccess: () => qc.invalidateQueries({ queryKey: ['expense-cats'] }), onError: (e) => alert(e.response?.data?.message || 'Failed') });

  const items = data?.items || [];
  const catList = Array.isArray(categories) ? categories : (categories?.items || []);

  return (
    <div className="space-y-4">
      <h2 className="text-2xl font-bold text-[#173D2A]">Expenses</h2>
      <div className="flex gap-2">
        <Button variant="secondary" onClick={() => window.open('/api/v1/expenses/export/csv', '_blank')}>Export CSV</Button>
      </div>
      {stats && (
        <div className="grid grid-cols-2 md:grid-cols-4 gap-3">
          <Card><CardContent><div className="text-sm text-gray-500">Today</div><div className="text-xl font-bold">{stats.todayTotal}</div></CardContent></Card>
          <Card><CardContent><div className="text-sm text-gray-500">Total</div><div className="text-xl font-bold">{stats.totalExpenses}</div></CardContent></Card>
          <Card><CardContent><div className="text-sm text-gray-500">Paid</div><div className="text-xl font-bold">{stats.paidTotal}</div></CardContent></Card>
          <Card><CardContent><div className="text-sm text-gray-500">Pending</div><div className="text-xl font-bold">{stats.pendingCount}</div></CardContent></Card>
        </div>
      )}
      <Card><CardContent>
        <form onSubmit={e => { e.preventDefault(); create.mutate({ ...form, category: Number(form.category), amount: Number(form.amount) }); }} className="grid grid-cols-1 md:grid-cols-6 gap-3">
          <input placeholder="Title" value={form.title} onChange={e => setForm({ ...form, title: e.target.value })} className="border rounded px-3 py-2" />
          <select value={form.category} onChange={e => setForm({ ...form, category: e.target.value })} className="border rounded px-3 py-2">
            {catList.map(c => <option key={c.id} value={c.id}>{c.name}</option>)}
            <option value={7}>Other</option>
          </select>
          <input type="number" step="0.01" placeholder="Amount" value={form.amount} onChange={e => setForm({ ...form, amount: e.target.value })} className="border rounded px-3 py-2" />
          <input placeholder="Description" value={form.description} onChange={e => setForm({ ...form, description: e.target.value })} className="border rounded px-3 py-2" />
          <input placeholder="Payee" value={form.payee || ''} onChange={e => setForm({ ...form, payee: e.target.value })} className="border rounded px-3 py-2" />
          <Button type="submit">Add</Button>
        </form>
      </CardContent></Card>
      <Card><CardContent className="p-0">
        <table className="w-full text-sm">
          <thead className="bg-gray-50"><tr><th className="text-left p-3">Number</th><th className="text-left p-3">Title</th><th className="text-left p-3">Category</th><th className="text-left p-3">Amount</th><th className="text-left p-3">Paid</th><th className="text-left p-3">Status</th><th className="text-left p-3">Receipt</th><th className="text-left p-3">Actions</th></tr></thead>
          <tbody>{items.map(e => (
            <tr key={e.id} className="border-t">
              <td className="p-3"><Link to={`/expenses/${e.id}`} className="text-[#2E7D32] underline">{e.expenseNumber}</Link></td>
              <td className="p-3">{e.title}</td>
              <td className="p-3">{e.category}</td>
              <td className="p-3">{e.amount}</td>
              <td className="p-3">{e.paidAmount}</td>
              <td className="p-3">{STATUS[e.status]}</td>
              <td className="p-3">{e.receiptUrl ? <a href={e.receiptUrl} target="_blank" rel="noreferrer" className="text-blue-600">View</a> : '-'}</td>
              <td className="p-3 flex gap-1 flex-wrap">
                {e.status === 0 && <Button variant="secondary" onClick={() => submit.mutate(e.id)}>Submit</Button>}
                {e.status === 1 && <Button variant="secondary" onClick={() => approve.mutate(e.id)}>Approve</Button>}
                {e.status === 1 && <Button variant="danger" onClick={() => reject.mutate({ id: e.id, reason: 'Rejected' })}>Reject</Button>}
                {(e.status === 2 || e.status === 1) && <Button variant="secondary" onClick={() => setPayId(e.id)}>Pay</Button>}
                {e.status !== 4 && e.status !== 5 && <Button variant="danger" onClick={() => cancel.mutate(e.id)}>Cancel</Button>}
                <label className="cursor-pointer text-blue-600 text-sm"><input type="file" className="hidden" onChange={ev => { if (ev.target.files?.[0]) upload.mutate({ id: e.id, file: ev.target.files[0] }); }} />Upload</label>
                <Button variant="danger" onClick={() => del.mutate(e.id)}>Del</Button>
              </td>
            </tr>
          ))}</tbody>
        </table>
      </CardContent></Card>
      {payId && (
        <div className="fixed inset-0 bg-black/40 flex items-center justify-center p-4 z-50">
          <div className="bg-white rounded-lg p-6 w-full max-w-sm space-y-3">
            <h3 className="font-semibold">Record Payment</h3>
            <input type="number" step="0.01" placeholder="Amount" value={payAmt} onChange={e => setPayAmt(e.target.value)} className="w-full border rounded px-3 py-2" />
            <div className="flex gap-2 justify-end">
              <Button variant="secondary" onClick={() => { setPayId(null); setPayAmt(''); }}>Cancel</Button>
              <Button onClick={() => pay.mutate({ id: payId, amount: payAmt })}>Pay</Button>
            </div>
          </div>
        </div>
      )}
      <Card><CardContent>
        <h3 className="font-semibold mb-2">Expense Categories</h3>
        <div className="flex gap-2 mb-3">
          <input placeholder="New category" id="newcat" className="border rounded px-3 py-2" />
          <Button onClick={() => { const v = document.getElementById('newcat').value; if (v) createCat.mutate(v); }}>Add</Button>
        </div>
        <ul className="text-sm space-y-1">
          {catList.map(c => (
            <li key={c.id} className="flex justify-between items-center border rounded px-3 py-2 gap-2">
              <input defaultValue={c.name} id={`cat-${c.id}`} className="border rounded px-2 py-1 flex-1" />
              <Button variant="secondary" onClick={() => { const v = document.getElementById(`cat-${c.id}`).value; if (v) updCat.mutate({ id: c.id, name: v }); }}>Save</Button>
              <Button variant="danger" onClick={() => delCat.mutate(c.id)}>Delete</Button>
            </li>
          ))}
        </ul>
      </CardContent></Card>
    </div>
  );
}
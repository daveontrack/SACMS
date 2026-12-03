import { useState } from 'react';
import { Link } from 'react-router-dom';
import { useQuery, useMutation, useQueryClient } from '@tanstack/react-query';
import api from '../services/api';
import { Card, CardContent } from '../components/ui/Card';
import Button from '../components/ui/Button';

const types = ['Individual','Retailer','Wholesaler','Organization'];

export default function Customers() {
  const qc = useQueryClient();
  const [search, setSearch] = useState('');
  const [type, setType] = useState('');
  const [region, setRegion] = useState('');
  const [status, setStatus] = useState('');
  const [hasBalance, setHasBalance] = useState('');
  const [page, setPage] = useState(1);
  const [showForm, setShowForm] = useState(false);
  const [detail, setDetail] = useState(null);
  const [form, setForm] = useState({ fullName: '', phone: '', email: '', customerType: 0, creditLimit: 0, region: '', customerCode: '' });

  const params = { search, page, pageSize: 20 };
  if (type) params.type = type;
  if (region) params.region = region;
  if (status !== '') params.active = status;
  if (hasBalance !== '') params.hasBalance = hasBalance;

  const { data } = useQuery({ queryKey: ['customers', search, type, region, status, hasBalance, page], queryFn: async () => (await api.get('/customers', { params })).data });
  const { data: stats } = useQuery({ queryKey: ['customerStats'], queryFn: async () => (await api.get('/customers/statistics')).data });
  const { data: detailData } = useQuery({ queryKey: ['customerDetail', detail], queryFn: async () => detail ? (await api.get(`/customers/${detail}`)).data : null, enabled: !!detail });
  const { data: balanceData } = useQuery({ queryKey: ['customerBalance', detail], queryFn: async () => detail ? (await api.get(`/customers/${detail}/balance`)).data : null, enabled: !!detail });
  const { data: txData } = useQuery({ queryKey: ['customerTx', detail], queryFn: async () => detail ? (await api.get(`/customers/${detail}/transactions`)).data : null, enabled: !!detail });

  const create = useMutation({ mutationFn: (d) => api.post('/customers', d), onSuccess: () => { qc.invalidateQueries({ queryKey: ['customers'] }); qc.invalidateQueries({ queryKey: ['customerStats'] }); setShowForm(false); } });
  const toggleStatus = useMutation({ mutationFn: ({ id, active }) => api.patch(`/customers/${id}/status?isActive=${active}`), onSuccess: () => qc.invalidateQueries({ queryKey: ['customers'] }) });
  const del = useMutation({ mutationFn: (id) => api.delete(`/customers/${id}`), onSuccess: () => { qc.invalidateQueries({ queryKey: ['customers'] }); qc.invalidateQueries({ queryKey: ['customerStats'] }); } });

  const submit = (e) => {
    e.preventDefault();
    create.mutate({ ...form, customerType: Number(form.customerType), creditLimit: Number(form.creditLimit) });
  };

  const items = data?.items || [];
  const regions = [...new Set(items.map(c=>c.region).filter(Boolean))];

  return (
    <div className="space-y-4">
      <div className="flex items-center justify-between">
        <h2 className="text-2xl font-bold text-[#173D2A]">Customers</h2>
        <Button onClick={() => setShowForm(!showForm)}>{showForm ? 'Cancel' : 'New Customer'}</Button>
      </div>

      {stats && (
        <div className="grid grid-cols-2 md:grid-cols-6 gap-3">
          <Card><CardContent><div className="text-xs text-gray-500">Total</div><div className="text-xl font-bold">{stats.total}</div></CardContent></Card>
          <Card><CardContent><div className="text-xs text-gray-500">Active</div><div className="text-xl font-bold">{stats.active}</div></CardContent></Card>
          <Card><CardContent><div className="text-xs text-gray-500">Inactive</div><div className="text-xl font-bold">{stats.inactive}</div></CardContent></Card>
          <Card><CardContent><div className="text-xs text-gray-500">New this month</div><div className="text-xl font-bold">{stats.newThisMonth}</div></CardContent></Card>
          <Card><CardContent><div className="text-xs text-gray-500">With balance</div><div className="text-xl font-bold">{stats.withOutstanding}</div></CardContent></Card>
          <Card><CardContent><div className="text-xs text-gray-500">Total debt</div><div className="text-xl font-bold">{stats.totalOutstanding}</div></CardContent></Card>
        </div>
      )}

      <input value={search} onChange={e => { setSearch(e.target.value); setPage(1); }} placeholder="Search customers..." className="w-full md:w-80 border rounded px-3 py-2" />

      <div className="flex flex-wrap gap-3">
        <select value={type} onChange={e=>{setType(e.target.value);setPage(1);}} className="border rounded px-3 py-2">
          <option value="">All types</option>
          {types.map((t,i)=><option key={i} value={t}>{t}</option>)}
        </select>
        <select value={region} onChange={e=>{setRegion(e.target.value);setPage(1);}} className="border rounded px-3 py-2">
          <option value="">All regions</option>
          {regions.map(r=><option key={r} value={r}>{r}</option>)}
        </select>
        <select value={status} onChange={e=>{setStatus(e.target.value);setPage(1);}} className="border rounded px-3 py-2">
          <option value="">All status</option>
          <option value="true">Active</option>
          <option value="false">Inactive</option>
        </select>
        <select value={hasBalance} onChange={e=>{setHasBalance(e.target.value);setPage(1);}} className="border rounded px-3 py-2">
          <option value="">All balances</option>
          <option value="true">With outstanding</option>
        </select>
      </div>

      {showForm && (
        <Card><CardContent>
          <form onSubmit={submit} className="grid grid-cols-1 md:grid-cols-3 gap-3">
            <input required placeholder="Full Name" value={form.fullName} onChange={e => setForm({ ...form, fullName: e.target.value })} className="border rounded px-3 py-2" />
            <input required placeholder="Phone" value={form.phone} onChange={e => setForm({ ...form, phone: e.target.value })} className="border rounded px-3 py-2" />
            <input placeholder="Email" value={form.email} onChange={e => setForm({ ...form, email: e.target.value })} className="border rounded px-3 py-2" />
            <input placeholder="Customer Code" value={form.customerCode} onChange={e => setForm({ ...form, customerCode: e.target.value })} className="border rounded px-3 py-2" />
            <select value={form.customerType} onChange={e => setForm({ ...form, customerType: e.target.value })} className="border rounded px-3 py-2">
              <option value={0}>Individual</option><option value={1}>Retailer</option><option value={2}>Wholesaler</option><option value={3}>Organization</option>
            </select>
            <input type="number" placeholder="Credit Limit" value={form.creditLimit} onChange={e => setForm({ ...form, creditLimit: e.target.value })} className="border rounded px-3 py-2" />
            <input placeholder="Region" value={form.region} onChange={e => setForm({ ...form, region: e.target.value })} className="border rounded px-3 py-2" />
            <Button type="submit">Save</Button>
          </form>
        </CardContent></Card>
      )}

      <Card><CardContent className="p-0">
        <table className="w-full text-sm">
          <thead className="bg-gray-50">
            <tr>
              <th className="text-left p-3">Name</th>
              <th className="text-left p-3">Phone</th>
              <th className="text-left p-3">Type</th>
              <th className="text-left p-3">Balance</th>
              <th className="text-left p-3">Available Credit</th>
              <th className="text-left p-3">Status</th>
              <th className="p-3"></th>
            </tr>
          </thead>
          <tbody>
            {items.map(c => (
              <tr key={c.id} className="border-t">
                <td className="p-3">{c.fullName}</td>
                <td className="p-3">{c.phone}</td>
                <td className="p-3">{c.customerType}</td>
                <td className="p-3">{c.outstandingBalance}</td>
                <td className="p-3">{c.availableCredit
}</td>
                <td className="p-3">{c.status}</td>
                <td className="p-3 flex gap-2">
                  <Link to={`/customers/${c.id}`} className="text-[#2E7D32] underline">Open</Link>
                  <Button onClick={() => setDetail(c.id)}>Details</Button>
                  <Button onClick={() => toggleStatus.mutate({ id: c.id, active: !c.isActive })}>{c.isActive?"Deactivate":"Activate"}</Button>
                  <Button onClick={() => del.mutate(c.id)}>Delete</Button>
                </td>
              </tr>
            ))}
          </tbody>
        </table>
        {items.length === 0 && <div className="p-6 text-center text-gray-500">No customers found</div>}
      </CardContent></Card>

      {data && data.totalCount > data.pageSize && (
        <div className="flex gap-2">
          <Button onClick={() => setPage(p=>Math.max(1,p-1))}>Prev</Button>
          <span className="self-center text-sm">Page {data.page} of {Math.ceil(data.totalCount/data.pageSize)}</span>
          <Button onClick={() => setPage(p=>p+1)}>Next</Button>
        </div>
      )}

      {detail && detailData && (
        <Card><CardContent>
          <h3 className="font-bold mb-2">Customer Details: {detailData.fullName}</h3>
          <div className="text-sm space-y-1">
            <div>Code: {detailData.customerCode}</div>
            <div>Phone: {detailData.phone}</div>
            <div>Email: {detailData.email}</div>
            <div>Region: {detailData.region}</div>
            <div>Type: {detailData.customerType}</div>
            {balanceData && <>
              <div>Credit Limit: {balanceData.creditLimit}</div>
              <div>Outstanding: {balanceData.outstandingBalance}</div>
              <div>Available: {balanceData.availableCredit}</div>
            </>}
          </div>
          <h4 className="font-bold mt-3">Transactions</h4>
          <ul className="text-sm">
            {(txData?.items || []).map((t,i) => <li key={i}>{t.date?.slice(0,10)} - {t.type} {t.reference} - {t.amount} ({t.status})</li>)}
          </ul>
          <Button onClick={() => setDetail(null)}>Close</Button>
        </CardContent></Card>
      )}
    </div>
  );
}

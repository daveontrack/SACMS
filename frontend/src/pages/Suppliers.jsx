import { useState } from 'react';
import { Link } from 'react-router-dom';
import { useQuery, useMutation, useQueryClient } from '@tanstack/react-query';
import api from '../services/api';
import { Card, CardContent } from '../components/ui/Card';
import Button from '../components/ui/Button';

const types = ['Individual','Company','Manufacturer','Wholesaler','Distributor'];

export default function Suppliers() {
  const qc = useQueryClient();
  const [search, setSearch] = useState('');
  const [type, setType] = useState('');
  const [region, setRegion] = useState('');
  const [status, setStatus] = useState('');
  const [hasBalance, setHasBalance] = useState('');
  const [page, setPage] = useState(1);
  const [showForm, setShowForm] = useState(false);
  const [detail, setDetail] = useState(null);
  const [showPayment, setShowPayment] = useState(false);
  const [payForm, setPayForm] = useState({ amount: '', method: 0, reference: '', notes: '', paymentDate: '' });
  const [allocations, setAllocations] = useState([]);
  const [form, setForm] = useState({ supplierName: '', phone: '', email: '', supplierType: 1, creditLimit: 0, region: '', supplierCode: '', contactPerson: '' });

  const params = { search, page, pageSize: 20 };
  if (type) params.type = type;
  if (region) params.region = region;
  if (status !== '') params.active = status;
  if (hasBalance !== '') params.hasBalance = hasBalance;

  const { data } = useQuery({ queryKey: ['suppliers', search, type, region, status, hasBalance, page], queryFn: async () => (await api.get('/suppliers', { params })).data });
  const { data: stats } = useQuery({ queryKey: ['supplierStats'], queryFn: async () => (await api.get('/suppliers/statistics')).data });
  const { data: detailData } = useQuery({ queryKey: ['supplierDetail', detail], queryFn: async () => detail ? (await api.get(`/suppliers/${detail}`)).data : null, enabled: !!detail });
  const { data: balanceData } = useQuery({ queryKey: ['supplierBalance', detail], queryFn: async () => detail ? (await api.get(`/suppliers/${detail}/balance`)).data : null, enabled: !!detail });
  const { data: txData } = useQuery({ queryKey: ['supplierTx', detail], queryFn: async () => detail ? (await api.get(`/suppliers/${detail}/transactions`)).data : null, enabled: !!detail });
  const { data: payData } = useQuery({ queryKey: ['supplierPayments', detail], queryFn: async () => detail ? (await api.get(`/payments/supplier/${detail}`)).data : [], enabled: !!detail });
  const { data: purchData } = useQuery({ queryKey: ['supplierPurchases', detail], queryFn: async () => detail ? (await api.get(`/purchases`, { params: { supplierId: detail, pageSize: 50 } })).data : null, enabled: !!detail });

  const create = useMutation({ mutationFn: (d) => api.post('/suppliers', d), onSuccess: () => { qc.invalidateQueries({ queryKey: ['suppliers'] }); qc.invalidateQueries({ queryKey: ['supplierStats'] }); setShowForm(false); } });
  const recordPayment = useMutation({ mutationFn: (d) => api.post('/payments', d), onSuccess: () => { qc.invalidateQueries({ queryKey: ['suppliers'] }); qc.invalidateQueries({ queryKey: ['supplierBalance', detail] }); qc.invalidateQueries({ queryKey: ['supplierPayments', detail] }); qc.invalidateQueries({ queryKey: ['supplierTx', detail] }); setShowPayment(false); setPayForm({ amount: '', method: 0, reference: '', notes: '', paymentDate: '' }); } });
  const toggleStatus = useMutation({ mutationFn: ({ id, active }) => api.patch(`/suppliers/${id}/status?isActive=${active}`), onSuccess: () => qc.invalidateQueries({ queryKey: ['suppliers'] }) });
  const del = useMutation({ mutationFn: (id) => api.delete(`/suppliers/${id}`), onSuccess: () => { qc.invalidateQueries({ queryKey: ['suppliers'] }); qc.invalidateQueries({ queryKey: ['supplierStats'] }); } });

  const submit = (e) => { e.preventDefault(); create.mutate({ ...form, supplierType: Number(form.supplierType), creditLimit: Number(form.creditLimit) }); };

  const items = data?.items || [];
  const regions = [...new Set(items.map(s=>s.region).filter(Boolean))];

  return (
    <div className="space-y-4">
      <div className="flex items-center justify-between">
        <h2 className="text-2xl font-bold text-[#173D2A]">Suppliers</h2>
        <Button onClick={() => setShowForm(!showForm)}>{showForm ? 'Cancel' : 'New Supplier'}</Button>
      </div>

      {stats && (
        <div className="grid grid-cols-2 md:grid-cols-6 gap-3">
          <Card><CardContent><div className="text-xs text-gray-500">Total</div><div className="text-xl font-bold">{stats.total}</div></CardContent></Card>
          <Card><CardContent><div className="text-xs text-gray-500">Active</div><div className="text-xl font-bold">{stats.active}</div></CardContent></Card>
          <Card><CardContent><div className="text-xs text-gray-500">Inactive</div><div className="text-xl font-bold">{stats.inactive}</div></CardContent></Card>
          <Card><CardContent><div className="text-xs text-gray-500">New this month</div><div className="text-xl font-bold">{stats.newThisMonth}</div></CardContent></Card>
          <Card><CardContent><div className="text-xs text-gray-500">With payable</div><div className="text-xl font-bold">{stats.withOutstanding}</div></CardContent></Card>
          <Card><CardContent><div className="text-xs text-gray-500">Total payable</div><div className="text-xl font-bold">{stats.totalOutstanding}</div></CardContent></Card>
        </div>
      )}

      <input value={search} onChange={e => { setSearch(e.target.value); setPage(1); }} placeholder="Search suppliers..." className="w-full md:w-80 border rounded px-3 py-2" />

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
            <input required placeholder="Supplier Name" value={form.supplierName} onChange={e => setForm({ ...form, supplierName: e.target.value })} className="border rounded px-3 py-2" />
            <input required placeholder="Phone" value={form.phone} onChange={e => setForm({ ...form, phone: e.target.value })} className="border rounded px-3 py-2" />
            <input placeholder="Email" value={form.email} onChange={e => setForm({ ...form, email: e.target.value })} className="border rounded px-3 py-2" />
            <input placeholder="Supplier Code" value={form.supplierCode} onChange={e => setForm({ ...form, supplierCode: e.target.value })} className="border rounded px-3 py-2" />
            <input placeholder="Contact Person" value={form.contactPerson} onChange={e => setForm({ ...form, contactPerson: e.target.value })} className="border rounded px-3 py-2" />
            <select value={form.supplierType} onChange={e => setForm({ ...form, supplierType: e.target.value })} className="border rounded px-3 py-2">
              {types.map((t,i)=><option key={i} value={i}>{t}</option>)}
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
            {items.map(s => (
              <tr key={s.id} className="border-t">
                <td className="p-3">{s.supplierName}</td>
                <td className="p-3">{s.phone}</td>
                <td className="p-3">
{s.supplierType}</td>
                <td className="p-3">{s.outstandingBalance}</td>
                <td className="p-3">{s.availableCredit}</td>
                <td className="p-3">{s.isActive?"Active":"Inactive"}</td>
                <td className="p-3 flex gap-2">
                  <Link to={`/suppliers/${s.id}`} className="text-[#2E7D32] underline">Open</Link>
                  <Button onClick={() => setDetail(s.id)}>Details</Button>
                  <Button onClick={() => toggleStatus.mutate({ id: s.id, active: !s.isActive })}>{s.isActive?"Deactivate":"Activate"}</Button>
                  <Button onClick={() => del.mutate(s.id)}>Delete</Button>
                </td>
              </tr>
            ))}
          </tbody>
        </table>
        {items.length === 0 && <div className="p-6 text-center text-gray-500">No suppliers found</div>}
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
          <h3 className="font-bold mb-2">Supplier Details: {detailData.supplierName}</h3>
          <div className="text-sm space-y-1">
            <div>Code: {detailData.supplierCode}</div>
            <div>Phone: {detailData.phone}</div>
            <div>Email: {detailData.email}</div>
            <div>Region: {detailData.region}</div>
            <div>Type: {detailData.supplierType}</div>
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
          <Button onClick={() => setShowPayment(true)}>Record Payment</Button>
          <Button onClick={() => setDetail(null)}>Close</Button>
        </CardContent></Card>
      )}

      {showPayment && detailData && (
        <Card><CardContent>
          <h3 className="font-bold mb-2">Record Payment to {detailData.supplierName}</h3>
          <div className="text-sm mb-2">Outstanding: {balanceData?.outstandingBalance} | Available Credit: {balanceData?.availableCredit}</div>
          <form onSubmit={e => { e.preventDefault(); recordPayment.mutate({ supplierId: detail, amount: Number(payForm.amount), method: Number(payForm.method), reference: payForm.reference, notes: payForm.notes, paymentDate: payForm.paymentDate || undefined, type: 1, allocations: allocations.filter(a => a.amount > 0).map(a => ({ purchaseId: a.purchaseId, amount: Number(a.amount) })) }); }} className="grid grid-cols-1 md:grid-cols-3 gap-3">
            <input required type="number" placeholder="Amount" value={payForm.amount} onChange={e => setPayForm({ ...payForm, amount: e.target.value })} className="border rounded px-3 py-2" />
            <select value={payForm.method} onChange={e => setPayForm({ ...payForm, method: e.target.value })} className="border rounded px-3 py-2">
              <option value={0}>Cash</option><option value={1}>Bank Transfer</option><option value={2}>CBE Birr</option><option value={3}>Telebirr</option><option value={5}>Other</option>
            </select>
            <input placeholder="Reference" value={payForm.reference} onChange={e => setPayForm({ ...payForm, reference: e.target.value })} className="border rounded px-3 py-2" />
            <input type="date" value={payForm.paymentDate} onChange={e => setPayForm({ ...payForm, paymentDate: e.target.value })} className="border rounded px-3 py-2" />
            <input placeholder="Notes" value={payForm.notes} onChange={e => setPayForm({ ...payForm, notes: e.target.value })} className="border rounded px-3 py-2" />
            <Button type="submit">Record</Button>
            <Button onClick={() => setShowPayment(false)}>Cancel</Button>
          </form>
          <h4 className="font-bold mt-3">Outstanding Purchases</h4>
          <ul className="text-sm">
            {(purchData?.items || []).filter(p => (p.totalAmount - p.paidAmount) > 0).map(p => {
              const alloc = allocations.find(a => a.purchaseId === p.id);
              return (
                <li key={p.id} className="flex gap-2 items-center">
                  <input type="checkbox" checked={!!alloc} onChange={e => {
                    if (e.target.checked) setAllocations([...allocations, { purchaseId: p.id, amount: p.totalAmount - p.paidAmount }]);
                    else setAllocations(allocations.filter(a => a.purchaseId !== p.id));
                  }} />
                  {p.purchaseNumber} - outstanding {p.totalAmount - p.paidAmount}
                  {alloc && <input type="number" value={alloc.amount} onChange={e => setAllocations(allocations.map(a => a.purchaseId === p.id ? { ...a, amount: e.target.value } : a))} className="border rounded px-2 py-1 w-24" />}
                </li>
              );
            })}
          </ul>
          <h4 className="font-bold mt-3">Payment History</h4>
          <ul className="text-sm">
            {(payData || []).map(p => <li key={p.id}>{p.paymentDate?.slice(0,10)} - {p.amount} ({p.method}) {p.reference}</li>)}
          </ul>
        </CardContent></Card>
      )}
    </div>
  );
}

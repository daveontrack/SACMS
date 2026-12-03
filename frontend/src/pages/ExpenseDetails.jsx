import { useState } from 'react';
import { useParams, Link } from 'react-router-dom';
import { useQuery, useMutation, useQueryClient } from '@tanstack/react-query';
import api from '../services/api';
import { Card, CardContent } from '../components/ui/Card';
import Button from '../components/ui/Button';

const money = (v) => `${Number(v ?? 0).toLocaleString('en-ET', { minimumFractionDigits: 2 })} ETB`;
const date = (v) => v ? new Date(v).toLocaleString('en-GB') : '-';
const STATUS = ['Draft', 'Pending', 'Approved', 'Rejected', 'Paid', 'Cancelled'];

export default function ExpenseDetails() {
  const { id } = useParams();
  const qc = useQueryClient();
  const [message, setMessage] = useState('');
  const [amount, setAmount] = useState('');
  const [reason, setReason] = useState('');
  const { data: e, isLoading, isError } = useQuery({ queryKey: ['expense', id], queryFn: async () => (await api.get(`/expenses/${id}`)).data });

  const approve = useMutation({
    mutationFn: () => api.post(`/expenses/${id}/approve`),
    onSuccess: () => { setMessage('Expense approved.'); qc.invalidateQueries({ queryKey: ['expense', id] }); },
    onError: (err) => setMessage(err.response?.data?.message || 'Approval failed.'),
  });
  const reject = useMutation({
    mutationFn: () => api.post(`/expenses/${id}/reject`, reason),
    onSuccess: () => { setMessage('Expense rejected.'); qc.invalidateQueries({ queryKey: ['expense', id] }); },
    onError: (err) => setMessage(err.response?.data?.message || 'Rejection failed.'),
  });
  const pay = useMutation({
    mutationFn: () => api.post(`/expenses/${id}/pay`, { amount: Number(amount), method: 0 }),
    onSuccess: () => { setMessage('Payment recorded.'); setAmount(''); qc.invalidateQueries({ queryKey: ['expense', id] }); },
    onError: (err) => setMessage(err.response?.data?.message || 'Payment failed.'),
  });

  if (isLoading) return <div className="p-6">Loading expense...</div>;
  if (isError || !e) return <div className="p-6 text-red-600">Expense not found. <Link className="underline" to="/expenses">Back</Link></div>;

  const statusName = STATUS[e.status] ?? e.status;

  return (
    <div className="space-y-4">
      <div className="flex items-center justify-between">
        <h2 className="text-2xl font-bold text-[#173D2A]">{e.expenseNumber}</h2>
        <Link to="/expenses" className="text-sm underline">Back to expenses</Link>
      </div>

      {message && <div className="rounded bg-green-50 border border-green-200 p-3 text-sm">{message}</div>}

      <div className="grid grid-cols-1 md:grid-cols-3 gap-3">
        <Card><CardContent>
          <div className="text-xs text-gray-500">Expense</div>
          <div className="text-sm font-semibold">{e.title || '-'}</div>
          <div className="text-sm mt-1">Category: {e.category}</div>
          <div className="text-sm">Payee: {e.payee || '-'}</div>
          <div className="text-sm">Date: {date(e.expenseDate)}</div>
          <div className="text-sm">Status: {statusName}</div>
        </CardContent></Card>
        <Card><CardContent>
          <div className="text-xs text-gray-500">Amount</div>
          <div className="text-sm">Total: <span className="font-bold">{money(e.amount)}</span></div>
          <div className="text-sm">Paid: {money(e.paidAmount)}</div>
          <div className="text-sm">Outstanding: {money(e.outstandingAmount ?? (e.amount - e.paidAmount))}</div>
        </CardContent></Card>
        <Card><CardContent>
          <div className="text-xs text-gray-500">Details</div>
          <div className="text-sm">Method: {e.paymentMethod}</div>
          <div className="text-sm">Reference: {e.paymentReference || '-'}</div>
          {e.rejectionReason && <div className="text-sm text-red-600">Rejected: {e.rejectionReason}</div>}
          {e.receiptUrl && <a href={e.receiptUrl} target="_blank" rel="noreferrer" className="text-sm text-[#2E7D32] underline">View receipt</a>}
        </CardContent></Card>
      </div>

      <Card><CardContent className="space-y-3">
        <h3 className="font-semibold">Actions</h3>
        {e.status === 1 && (
          <div className="flex flex-wrap gap-2 items-center">
            <Button onClick={() => approve.mutate()} disabled={approve.isPending}>Approve</Button>
            <input value={reason} onChange={ev => setReason(ev.target.value)} placeholder="Rejection reason" className="border rounded px-3 py-2" />
            <Button variant="danger" onClick={() => reject.mutate()} disabled={reject.isPending}>Reject</Button>
          </div>
        )}
        {(e.status === 2 || e.status === 1) && (
          <div className="flex flex-wrap gap-2 items-center">
            <input type="number" step="0.01" value={amount} onChange={ev => setAmount(ev.target.value)} placeholder="Payment amount" className="border rounded px-3 py-2" />
            <Button onClick={() => pay.mutate()} disabled={!amount || pay.isPending}>Record payment</Button>
          </div>
        )}
        {e.status === 4 && <div className="text-sm text-gray-500">This expense is fully paid.</div>}
        {e.status === 3 && <div className="text-sm text-gray-500">This expense was rejected.</div>}
        {e.status === 5 && <div className="text-sm text-gray-500">This expense was cancelled.</div>}
      </CardContent></Card>

      {e.notes && <Card><CardContent><div className="text-xs text-gray-500">Notes</div><div className="text-sm">{e.notes}</div></CardContent></Card>}
    </div>
  );
}
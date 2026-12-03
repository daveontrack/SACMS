import { useState } from 'react';
import { useParams, Link } from 'react-router-dom';
import { useQuery, useMutation, useQueryClient } from '@tanstack/react-query';
import api from '../services/api';
import { Card, CardContent } from '../components/ui/Card';
import Button from '../components/ui/Button';

const money = (v) => `${Number(v ?? 0).toLocaleString('en-ET', { minimumFractionDigits: 2 })} ETB`;
const date = (v) => v ? new Date(v).toLocaleDateString('en-GB') : '-';

export default function PurchaseDetails() {
  const { id } = useParams();
  const qc = useQueryClient();
  const [receive, setReceive] = useState({});
  const [message, setMessage] = useState('');

  const { data: p, isLoading, isError } = useQuery({ queryKey: ['purchase', id], queryFn: async () => (await api.get(`/purchases/${id}`)).data });

  const approve = useMutation({
    mutationFn: () => api.post(`/purchases/${id}/approve`),
    onSuccess: () => { setMessage('Purchase approved.'); qc.invalidateQueries({ queryKey: ['purchase', id] }); },
    onError: (e) => setMessage(e.response?.data?.message || 'Approval failed.'),
  });
  const cancel = useMutation({
    mutationFn: () => api.post(`/purchases/${id}/cancel`),
    onSuccess: () => { setMessage('Purchase cancelled.'); qc.invalidateQueries({ queryKey: ['purchase', id] }); },
    onError: (e) => setMessage(e.response?.data?.message || 'Cancel failed.'),
  });
  const receiveMutation = useMutation({
    mutationFn: (items) => api.post(`/purchases/${id}/receive`, { purchaseId: id, items }),
    onSuccess: () => { setMessage('Goods received.'); qc.invalidateQueries({ queryKey: ['purchase', id] }); },
    onError: (e) => setMessage(e.response?.data?.message || 'Receiving failed.'),
  });

  if (isLoading) return <div className="p-6">Loading purchase...</div>;
  if (isError || !p) return <div className="p-6 text-red-600">Purchase not found. <Link className="underline" to="/purchases">Back</Link></div>;

  const canApprove = p.status === 'Pending' || p.status === 'Draft';
  const canReceive = p.status === 'Approved' || p.status === 'PartiallyReceived';
  const canCancel = p.status !== 'Received' && p.status !== 'Cancelled';

  const submitReceive = () => {
    const items = Object.entries(receive)
      .filter(([, qty]) => Number(qty) > 0)
      .map(([itemId, qty]) => ({ purchaseItemId: itemId, quantity: Number(qty) }));
    if (items.length === 0) { setMessage('Enter a quantity to receive.'); return; }
    receiveMutation.mutate(items);
  };

  return (
    <div className="space-y-4">
      <div className="flex items-center justify-between">
        <h2 className="text-2xl font-bold text-[#173D2A]">Purchase {p.purchaseNumber}</h2>
        <Link to="/purchases" className="text-sm underline">Back to purchases</Link>
      </div>

      {message && <div className="rounded bg-green-50 border border-green-200 p-3 text-sm">{message}</div>}

      <div className="grid grid-cols-1 md:grid-cols-3 gap-3">
        <Card><CardContent>
          <div className="text-xs text-gray-500">Supplier</div>
          <div className="mt-1 text-sm">{p.supplierName || '-'}</div>
          <div className="mt-2 text-xs text-gray-500">Status</div>
          <div className="text-sm font-semibold">{p.status}</div>
        </CardContent></Card>
        <Card><CardContent>
          <div className="text-xs text-gray-500">Dates</div>
          <div className="text-sm">Ordered: {date(p.purchaseDate)}</div>
          <div className="text-sm">Expected: {date(p.expectedDeliveryDate)}</div>
        </CardContent></Card>
        <Card><CardContent>
          <div className="text-xs text-gray-500">Totals</div>
          <div className="text-sm">Subtotal: {money(p.subtotal)}</div>
          <div className="text-sm">Tax: {money(p.taxAmount)}</div>
          <div className="text-sm font-semibold">Total: {money(p.totalAmount)}</div>
          <div className="text-sm">Paid: {money(p.paidAmount)}</div>
        </CardContent></Card>
      </div>

      <div className="flex flex-wrap gap-2">
        {canApprove && <Button onClick={() => approve.mutate()} disabled={approve.isPending}>Approve</Button>}
        {canReceive && <Button onClick={submitReceive} disabled={receiveMutation.isPending}>Receive entered quantities</Button>}
        {canCancel && <Button variant="secondary" onClick={() => cancel.mutate()} disabled={cancel.isPending}>Cancel purchase</Button>}
        <Button variant="secondary" onClick={() => window.print()}>Print</Button>
      </div>

      <Card><CardContent className="p-0">
        <table className="w-full text-sm">
          <thead className="bg-gray-50"><tr>
            <th className="text-left p-3">Product</th><th className="text-left p-3">SKU</th><th className="text-left p-3">Ordered</th><th className="text-left p-3">Received</th><th className="text-left p-3">Unit price</th><th className="text-left p-3">Total</th><th className="text-left p-3">Receive now</th>
          </tr></thead>
          <tbody>
            {p.items?.map(item => {
              const remaining = item.quantity - item.receivedQuantity;
              return (
                <tr key={item.id} className="border-t">
                  <td className="p-3">{item.productName}</td>
                  <td className="p-3">{item.productSku}</td>
                  <td className="p-3">{item.quantity}</td>
                  <td className="p-3">{item.receivedQuantity}</td>
                  <td className="p-3">{money(item.unitPrice)}</td>
                  <td className="p-3">{money(item.total)}</td>
                  <td className="p-3">
                    {remaining > 0 && canReceive ? (
                      <input type="number" min="0" max={remaining} value={receive[item.id] ?? ''} onChange={e => setReceive({ ...receive, [item.id]: e.target.value })} className="w-20 border rounded px-2 py-1" />
                    ) : remaining > 0 ? `${remaining} pending` : 'Complete'}
                  </td>
                </tr>
              );
            })}
          </tbody>
        </table>
        {(!p.items || p.items.length === 0) && <div className="p-4 text-gray-500">No items on this purchase.</div>}
      </CardContent></Card>

      {p.notes && <Card><CardContent><div className="text-xs text-gray-500">Notes</div><div className="text-sm">{p.notes}</div></CardContent></Card>}
    </div>
  );
}
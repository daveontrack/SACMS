import { useState } from 'react';
import { useQuery, useQueryClient, useMutation } from '@tanstack/react-query';
import api from '../services/api';
import { Card, CardContent } from '../components/ui/Card';
import Button from '../components/ui/Button';

export default function Returns() {
  const qc = useQueryClient();
  const { data: returns } = useQuery({ queryKey: ['returns'], queryFn: async () => (await api.get('/returns', { params: { pageSize: 50 } })).data });
  const [receiveReturn, setReceiveReturn] = useState(null);
  const [receiveQtys, setReceiveQtys] = useState({});
  const [receiveConditions, setReceiveConditions] = useState({});
  const [saleId, setSaleId] = useState('');
  const [saleItemId, setSaleItemId] = useState('');
  const [qty, setQty] = useState('');
  const [reason, setReason] = useState('');

  const create = useMutation({
    mutationFn: (d) => api.post(`/returns`, { saleId: d.saleId, reason: d.reason, items: [{ saleItemId: d.saleItemId, quantity: Number(d.qty), condition: 0 }] }),
    onSuccess: () => { alert('Return created'); qc.invalidateQueries({ queryKey: ['returns'] }); },
    onError: (e) => alert(e.response?.data?.message || 'Failed'),
  });
  const approve = useMutation({
    mutationFn: (id) => api.post(`/returns/${id}/approve`),
    onSuccess: () => qc.invalidateQueries({ queryKey: ['returns'] }),
    onError: (e) => alert(e.response?.data?.message || 'Failed'),
  });
  const reject = useMutation({
    mutationFn: (id) => api.post(`/returns/${id}/reject`, null),
    onSuccess: () => qc.invalidateQueries({ queryKey: ['returns'] }),
    onError: (e) => alert(e.response?.data?.message || 'Failed'),
  });
  const refund = useMutation({
    mutationFn: ({ id, amount }) => api.post(`/returns/${id}/refunds`, { amount: Number(amount), method: 0 }),
    onSuccess: () => qc.invalidateQueries({ queryKey: ['returns'] }),
    onError: (e) => alert(e.response?.data?.message || 'Failed'),
  });
  const receive = useMutation({
    mutationFn: ({ id, items }) => api.post(`/returns/${id}/receive`, items),
    onSuccess: () => { qc.invalidateQueries({ queryKey: ['returns'] }); setReceiveReturn(null); setReceiveQtys({}); setReceiveConditions({}); },
    onError: (e) => alert(e.response?.data?.message || 'Failed'),
  });

  return (
    <div className="space-y-4">
      <h2 className="text-2xl font-bold text-[#173D2A]">Returns</h2>
      <Card><CardContent className="space-y-3">
        <h3 className="font-semibold">Create Return</h3>
        <input placeholder="Sale ID (GUID)" value={saleId} onChange={e => setSaleId(e.target.value)} className="w-full border rounded px-3 py-2" />
        <input placeholder="Sale Item ID (GUID)" value={saleItemId} onChange={e => setSaleItemId(e.target.value)} className="w-full border rounded px-3 py-2" />
        <input type="number" placeholder="Quantity" value={qty} onChange={e => setQty(e.target.value)} className="w-full border rounded px-3 py-2" />
        <input placeholder="Reason" value={reason} onChange={e => setReason(e.target.value)} className="w-full border rounded px-3 py-2" />
        <Button onClick={() => create.mutate({ saleId, saleItemId, qty, reason })}>Create Return</Button>
      </CardContent></Card>
      <Card><CardContent className="p-0">
        <table className="w-full text-sm">
          <thead className="bg-gray-50"><tr><th className="text-left p-3">Number</th><th className="text-left p-3">Status</th><th className="text-left p-3">Total</th><th className="text-left p-3">Refunded</th><th className="text-left p-3">Actions</th></tr></thead>
          <tbody>{(returns?.items || []).map(r => (
            <tr key={r.id} className="border-t">
              <td className="p-3">{r.returnNumber}</td>
              <td className="p-3">{r.status}</td>
              <td className="p-3">{r.totalAmount}</td>
              <td className="p-3">{r.refundedAmount}</td>
              <td className="p-3 flex gap-1 flex-wrap">
                {r.status === 1 && <Button variant="secondary" onClick={() => approve.mutate(r.id)}>Approve</Button>}
                {r.status === 1 && <Button variant="danger" onClick={() => reject.mutate(r.id)}>Reject</Button>}
                {(r.status === 2 || r.status === 6) && <Button variant="secondary" onClick={() => { setReceiveReturn(r); setReceiveQtys({}); setReceiveConditions({}); }}>Receive</Button>}
                {(r.status === 2 || r.status === 6 || r.status === 7) && <Button variant="secondary" onClick={() => { const amt = prompt('Refund amount'); if (amt) refund.mutate({ id: r.id, amount: amt }); }}>Refund</Button>}
              </td>
            </tr>
          ))}</tbody>
        </table>
      </CardContent></Card>
      {receiveReturn && (
        <div className="fixed inset-0 bg-black/40 flex items-center justify-center p-4 z-50">
          <div className="bg-white rounded-lg p-6 w-full max-w-3xl space-y-3">
            <h3 className="font-semibold">Receive Return — {receiveReturn.returnNumber}</h3>
            <table className="w-full text-sm">
              <thead><tr><th className="text-left p-2">Product</th><th className="text-left p-2">Qty</th><th className="text-left p-2">Received</th><th className="text-left p-2">Receive Now</th><th className="text-left p-2">Condition</th></tr></thead>
              <tbody>
                {receiveReturn.items.map(it => (
                  <tr key={it.id} className="border-t">
                    <td className="p-2">{it.productName}</td>
                    <td className="p-2">{it.quantity}</td>
                    <td className="p-2">{it.quantityReceived}</td>
                    <td className="p-2"><input type="number" min="0" max={it.quantity - it.quantityReceived} value={receiveQtys[it.id] ?? ''} onChange={e => setReceiveQtys(q => ({ ...q, [it.id]: e.target.value }))} className="w-20 border rounded px-2 py-1" /></td>
                    <td className="p-2">
                      <select value={receiveConditions[it.id] ?? 0} onChange={e => setReceiveConditions(c => ({ ...c, [it.id]: Number(e.target.value) }))} className="border rounded px-2 py-1">
                        <option value={0}>Resellable</option>
                        <option value={1}>Damaged</option>
                        <option value={2}>Expired</option>
                      </select>
                    </td>
                  </tr>
                ))}
              </tbody>
            </table>
            <div className="flex gap-2 justify-end">
              <Button variant="secondary" onClick={() => { setReceiveReturn(null); setReceiveQtys({}); setReceiveConditions({}); }}>Cancel</Button>
              <Button onClick={() => receive.mutate({ id: receiveReturn.id, items: receiveReturn.items.filter(i => Number(receiveQtys[i.id]) > 0).map(i => ({ returnItemId: i.id, quantity: Number(receiveQtys[i.id]), condition: receiveConditions[i.id] ?? 0, restockDecision: (receiveConditions[i.id] ?? 0) === 0 ? 0 : 1 })) })}>Receive</Button>
            </div>
          </div>
        </div>
      )}
    </div>
  );
}

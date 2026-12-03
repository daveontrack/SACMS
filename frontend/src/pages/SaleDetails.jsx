import { useState } from 'react';
import { useParams, Link } from 'react-router-dom';
import { useQuery, useMutation, useQueryClient } from '@tanstack/react-query';
import api from '../services/api';
import { Card, CardContent } from '../components/ui/Card';
import Button from '../components/ui/Button';

const money = (v) => `${Number(v ?? 0).toLocaleString('en-ET', { minimumFractionDigits: 2 })} ETB`;
const date = (v) => v ? new Date(v).toLocaleString('en-GB') : '-';

export default function SaleDetails() {
  const { id } = useParams();
  const qc = useQueryClient();
  const [message, setMessage] = useState('');
  const { data: sale, isLoading, isError } = useQuery({ queryKey: ['sale', id], queryFn: async () => (await api.get(`/sales/${id}`)).data });
  const cancel = useMutation({
    mutationFn: () => api.post(`/sales/${id}/cancel`),
    onSuccess: () => { setMessage('Sale cancelled and stock restored.'); qc.invalidateQueries({ queryKey: ['sale', id] }); },
    onError: (e) => setMessage(e.response?.data?.message || 'Cancel failed.'),
  });

  if (isLoading) return <div className="p-6">Loading sale...</div>;
  if (isError || !sale) return <div className="p-6 text-red-600">Sale not found. <Link className="underline" to="/sales">Back to sales</Link></div>;

  const canCancel = sale.status !== 'Cancelled';

  return (
    <div className="space-y-4">
      <div className="flex items-center justify-between">
        <h2 className="text-2xl font-bold text-[#173D2A]">Sale {sale.invoiceNumber}</h2>
        <div className="flex gap-2">
          <Link to="/sales" className="text-sm underline self-center">Back to sales</Link>
          <Link to={`/sales/${id}/invoice`}><Button variant="secondary">Invoice</Button></Link>
        </div>
      </div>

      {message && <div className="rounded bg-green-50 border border-green-200 p-3 text-sm">{message}</div>}

      <div className="grid grid-cols-1 md:grid-cols-3 gap-3">
        <Card><CardContent>
          <div className="text-xs text-gray-500">Customer</div>
          <div className="text-sm font-semibold">{sale.customerName || 'Walk-in'}</div>
          <div className="text-sm mt-2">Date: {date(sale.saleDate)}</div>
          <div className="text-sm">Status: {sale.status}</div>
          <div className="text-sm">Payment: {sale.paymentStatus}</div>
        </CardContent></Card>
        <Card><CardContent>
          <div className="text-xs text-gray-500">Totals</div>
          <div className="text-sm">Subtotal: {money(sale.subtotal)}</div>
          <div className="text-sm">Discount: -{money(sale.discountAmount)}</div>
          <div className="text-sm">Tax: {money(sale.taxAmount)}</div>
          <div className="text-sm font-bold">Total: {money(sale.totalAmount)}</div>
        </CardContent></Card>
        <Card><CardContent>
          <div className="text-xs text-gray-500">Payment</div>
          <div className="text-sm">Paid: {money(sale.paidAmount)}</div>
          <div className="text-sm">Balance: {money(sale.totalAmount - sale.paidAmount)}</div>
          {sale.notes && <div className="text-xs text-gray-500 mt-2">Notes: {sale.notes}</div>}
        </CardContent></Card>
      </div>

      {canCancel && <div><Button variant="danger" onClick={() => cancel.mutate()} disabled={cancel.isPending}>Cancel sale</Button></div>}

      <Card><CardContent className="p-0">
        <table className="w-full text-sm">
          <thead className="bg-gray-50"><tr>
            <th className="text-left p-3">Product</th><th className="text-left p-3">SKU</th><th className="text-left p-3">Qty</th><th className="text-left p-3">Unit</th><th className="text-left p-3">Discount</th><th className="text-left p-3">Tax</th><th className="text-left p-3">Total</th>
          </tr></thead>
          <tbody>
            {sale.items?.map((it, i) => (
              <tr key={i} className="border-t">
                <td className="p-3">{it.productName}</td>
                <td className="p-3">{it.productSku}</td>
                <td className="p-3">{it.quantity}</td>
                <td className="p-3">{money(it.unitPrice)}</td>
                <td className="p-3">{money(it.discount)}</td>
                <td className="p-3">{money(it.taxAmount)}</td>
                <td className="p-3">{money(it.total)}</td>
              </tr>
            ))}
          </tbody>
        </table>
        {(!sale.items || sale.items.length === 0) && <div className="p-4 text-gray-500">No line items.</div>}
      </CardContent></Card>
    </div>
  );
}
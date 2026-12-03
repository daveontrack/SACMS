import { useParams, Link } from 'react-router-dom';
import { useQuery } from '@tanstack/react-query';
import api from '../services/api';
import Button from '../components/ui/Button';

const money = (v) => `${Number(v ?? 0).toLocaleString('en-ET', { minimumFractionDigits: 2 })} ETB`;
const date = (v) => v ? new Date(v).toLocaleString('en-GB') : '-';

export default function SalesInvoice() {
  const { id } = useParams();
  const { data: sale, isLoading, isError } = useQuery({ queryKey: ['invoice', id], queryFn: async () => (await api.get(`/sales/${id}/invoice`)).data });

  if (isLoading) return <div className="p-6">Loading invoice...</div>;
  if (isError || !sale) return <div className="p-6 text-red-600">Invoice not found. <Link className="underline" to="/sales">Back to sales</Link></div>;

  return (
    <div className="space-y-4">
      <div className="flex items-center justify-between print:hidden">
        <Link to="/sales" className="text-sm underline">Back to sales</Link>
        <Button onClick={() => window.print()}>Print / Save PDF</Button>
      </div>

      <div className="bg-white border rounded p-8 max-w-3xl mx-auto">
        <div className="flex justify-between items-start border-b pb-4">
          <div>
            <h2 className="text-xl font-bold text-[#173D2A]">Sales Invoice</h2>
            <div className="text-sm text-gray-600">{sale.invoiceNumber}</div>
          </div>
          <div className="text-right text-sm">
            <div>Date: {date(sale.saleDate)}</div>
            <div>Status: {sale.status}</div>
            <div>Payment: {sale.paymentStatus}</div>
          </div>
        </div>

        <div className="mt-4 text-sm">
          <div className="text-gray-500">Billed to</div>
          <div className="font-semibold">{sale.customerName || 'Walk-in customer'}</div>
        </div>

        <table className="w-full text-sm mt-6">
          <thead className="border-b"><tr>
            <th className="text-left py-2">Product</th><th className="text-left py-2">SKU</th><th className="text-right py-2">Qty</th><th className="text-right py-2">Unit</th><th className="text-right py-2">Discount</th><th className="text-right py-2">Tax</th><th className="text-right py-2">Total</th>
          </tr></thead>
          <tbody>
            {sale.items?.map((it, i) => (
              <tr key={i} className="border-b">
                <td className="py-2">{it.productName}</td>
                <td className="py-2">{it.productSku}</td>
                <td className="py-2 text-right">{it.quantity}</td>
                <td className="py-2 text-right">{money(it.unitPrice)}</td>
                <td className="py-2 text-right">{money(it.discount)}</td>
                <td className="py-2 text-right">{money(it.taxAmount)}</td>
                <td className="py-2 text-right">{money(it.total)}</td>
              </tr>
            ))}
          </tbody>
        </table>

        <div className="mt-4 ml-auto w-64 text-sm space-y-1">
          <div className="flex justify-between"><span>Subtotal</span><span>{money(sale.subtotal)}</span></div>
          <div className="flex justify-between"><span>Discount</span><span>-{money(sale.discountAmount)}</span></div>
          <div className="flex justify-between"><span>Tax / VAT</span><span>{money(sale.taxAmount)}</span></div>
          <div className="flex justify-between font-bold border-t pt-1"><span>Total</span><span>{money(sale.totalAmount)}</span></div>
          <div className="flex justify-between"><span>Paid</span><span>{money(sale.paidAmount)}</span></div>
          <div className="flex justify-between"><span>Balance</span><span>{money(sale.totalAmount - sale.paidAmount)}</span></div>
        </div>

        {sale.notes && <div className="mt-6 text-sm"><div className="text-gray-500">Notes</div>{sale.notes}</div>}
        <div className="mt-8 text-center text-xs text-gray-500">Thank you for your business.</div>
      </div>
    </div>
  );
}
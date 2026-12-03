import { useState } from 'react';
import { useQuery, useMutation } from '@tanstack/react-query';
import api from '../services/api';
import { Card, CardContent } from '../components/ui/Card';
import Button from '../components/ui/Button';

export default function POS() {
  const [search, setSearch] = useState('');
  const [cart, setCart] = useState([]);
  const [customerId, setCustomerId] = useState('');
  const [paymentMethod, setPaymentMethod] = useState(0);
  const [paidAmount, setPaidAmount] = useState('');
  const [discount, setDiscount] = useState(0);
  const [taxRate, setTaxRate] = useState(0);

  const { data: products } = useQuery({
    queryKey: ['pos-products', search],
    queryFn: async () => (await api.get('/pos/products', { params: { search } })).data,
  });

  const checkout = useMutation({
    mutationFn: (payload) => api.post('/pos/checkout', payload),
    onSuccess: (r) => { alert('Sale completed: ' + r.data.invoiceNumber); setCart([]); setPaidAmount(''); },
    onError: (e) => alert(e.response?.data?.message || 'Checkout failed'),
  });

  const items = Array.isArray(products) ? products : (products?.items || []);

  const addToCart = (p) => {
    setCart(prev => {
      const ex = prev.find(c => c.productId === p.id);
      if (ex) return prev.map(c => c.productId === p.id ? { ...c, quantity: c.quantity + 1 } : c);
      return [...prev, { productId: p.id, name: p.name, price: p.sellingPrice, quantity: 1 }];
    });
  };

  const updateQty = (id, qty) => {
    if (qty <= 0) setCart(prev => prev.filter(c => c.productId !== id));
    else setCart(prev => prev.map(c => c.productId === id ? { ...c, quantity: qty } : c));
  };

  const remove = (id) => setCart(prev => prev.filter(c => c.productId !== id));

  const subtotal = cart.reduce((s, c) => s + c.price * c.quantity, 0);
  const tax = subtotal * (taxRate / 100);
  const total = subtotal + tax - Number(discount);

  const handleCheckout = () => {
    const payload = {
      customerId: customerId || null,
      items: cart.map(c => ({ productId: c.productId, quantity: c.quantity, unitPrice: c.price })),
      discountAmount: Number(discount),
      taxRate: Number(taxRate),
      paymentMethod: Number(paymentMethod),
      paidAmount: paidAmount ? Number(paidAmount) : total,
      isCredit: false,
    };
    checkout.mutate(payload);
  };

  return (
    <div className="grid grid-cols-1 lg:grid-cols-3 gap-4">
      <div className="lg:col-span-2 space-y-3">
        <input value={search} onChange={e => setSearch(e.target.value)} placeholder="Search products or scan barcode..." className="w-full border rounded px-3 py-2" />
        <div className="grid grid-cols-2 md:grid-cols-3 gap-2 max-h-[70vh] overflow-auto">
          {items.map(p => (
            <div key={p.id} onClick={() => addToCart(p)} className="bg-white border rounded p-3 cursor-pointer hover:shadow">
              <div className="font-medium text-sm">{p.name}</div>
              <div className="text-xs text-gray-500">{p.sku}</div>
              <div className="text-[#2E7D32] font-bold mt-1">{p.sellingPrice} ብር</div>
              <div className="text-xs text-gray-400">Stock: {p.stockQuantity}</div>
            </div>
          ))}
        </div>
      </div>
      <Card>
        <CardContent className="space-y-3">
          <h3 className="font-bold text-[#173D2A]">Cart</h3>
          <div className="space-y-2 max-h-60 overflow-auto">
            {cart.map(c => (
              <div key={c.productId} className="flex items-center justify-between text-sm">
                <div className="flex-1">{c.name}</div>
                <input type="number" value={c.quantity} onChange={e => updateQty(c.productId, Number(e.target.value))} className="w-14 border rounded px-1 py-0.5 mx-2" />
                <div>{(c.price * c.quantity).toFixed(2)}</div>
                <button onClick={() => remove(c.productId)} className="ml-2 text-red-500">×</button>
              </div>
            ))}
            {cart.length === 0 && <div className="text-gray-400 text-sm">Cart is empty</div>}
          </div>
          <div className="border-t pt-2 space-y-2 text-sm">
            <div className="flex justify-between"><span>Subtotal</span><span>{subtotal.toFixed(2)}</span></div>
            <div className="flex items-center gap-2">
              <span>Tax %</span>
              <input type="number" value={taxRate} onChange={e => setTaxRate(e.target.value)} className="border rounded px-2 py-1 w-20" />
              <span>{tax.toFixed(2)}</span>
            </div>
            <div className="flex items-center gap-2">
              <span>Discount</span>
              <input type="number" value={discount} onChange={e => setDiscount(e.target.value)} className="border rounded px-2 py-1 w-20" />
            </div>
            <div className="flex justify-between font-bold text-[#173D2A]"><span>Total</span><span>{total.toFixed(2)} ብር</span></div>
          </div>
          <div className="space-y-2">
            <input value={customerId} onChange={e => setCustomerId(e.target.value)} placeholder="Customer ID (optional)" className="w-full border rounded px-3 py-2 text-sm" />
            <select value={paymentMethod} onChange={e => setPaymentMethod(e.target.value)} className="w-full border rounded px-3 py-2 text-sm">
              <option value={0}>Cash</option><option value={1}>Bank Transfer</option><option value={2}>CBE Birr</option><option value={3}>Telebirr</option><option value={4}>Credit</option>
            </select>
            <input type="number" value={paidAmount} onChange={e => setPaidAmount(e.target.value)} placeholder="Paid amount" className="w-full border rounded px-3 py-2 text-sm" />
            <Button onClick={handleCheckout} disabled={cart.length === 0 || checkout.isPending} className="w-full">
              {checkout.isPending ? 'Processing...' : 'Complete Sale'}
            </Button>
          </div>
        </CardContent></Card>
    </div>
  );
}

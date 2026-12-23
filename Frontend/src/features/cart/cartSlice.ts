import { createSlice } from '@reduxjs/toolkit';
import type { PayloadAction } from '@reduxjs/toolkit';
import type { Product } from '../catalog/catalogApiSlice';

export interface LocalCartItem extends Product {
  cartItemKey: string;
  productVariantId: string;
  cartQuantity: number;
  selectedSize: string;
  selectedColor: string;
  deliveryCode?: string;
}

interface CartState {
  items: LocalCartItem[];
  isOpen: boolean;
}

export const loadCartItems = (): LocalCartItem[] => {
  try {
    const saved: unknown = JSON.parse(localStorage.getItem('cart') || '[]');
    if (!Array.isArray(saved)) return [];
    return saved.filter((item): item is LocalCartItem =>
      typeof item === 'object' && item !== null &&
      ['id', 'slug', 'productName', 'cartItemKey', 'productVariantId', 'selectedSize', 'selectedColor'].every(key => typeof item[key] === 'string') &&
      Number.isFinite(item.price) && item.price >= 0 &&
      Number.isFinite(item.discount) && item.discount >= 0 && item.discount <= item.price &&
      Number.isSafeInteger(item.cartQuantity) && item.cartQuantity > 0);
  } catch {
    return [];
  }
};

const persistCartItems = (items: LocalCartItem[]) => {
  try {
    if (items.length) localStorage.setItem('cart', JSON.stringify(items));
    else localStorage.removeItem('cart');
  } catch { /* The current cart remains usable when browser storage is unavailable. */ }
};

const initialState: CartState = {
  items: loadCartItems(),
  isOpen: false,
};

const cartSlice = createSlice({
  name: 'cart',
  initialState,
  reducers: {
    addToCart: (state, action: PayloadAction<{ product: Product; productVariantId: string; selectedSize: string; selectedColor: string; deliveryCode?: string; quantity?: number }>) => {
      const { product, productVariantId, selectedSize, selectedColor, deliveryCode, quantity = 1 } = action.payload;
      if (!Number.isSafeInteger(quantity) || quantity <= 0) return;
      const cartItemKey = `${product.id}:${productVariantId}`;
      const existingItem = state.items.find((item) => item.cartItemKey === cartItemKey);
      if (existingItem) {
        existingItem.cartQuantity += quantity;
      } else {
        state.items.push({
          ...product,
          cartItemKey,
          productVariantId,
          cartQuantity: quantity,
          selectedSize,
          selectedColor,
          deliveryCode,
        });
      }
      persistCartItems(state.items);
    },
    removeFromCart: (state, action: PayloadAction<string>) => {
      state.items = state.items.filter((item) => item.cartItemKey !== action.payload);
      persistCartItems(state.items);
    },
    updateQuantity: (state, action: PayloadAction<{ cartItemKey: string; quantity: number }>) => {
      if (!Number.isSafeInteger(action.payload.quantity)) return;
      const item = state.items.find((entry) => entry.cartItemKey === action.payload.cartItemKey);
      if (item) {
        item.cartQuantity = action.payload.quantity;
        if (item.cartQuantity <= 0) {
          state.items = state.items.filter((entry) => entry.cartItemKey !== action.payload.cartItemKey);
        }
      }
      persistCartItems(state.items);
    },
    clearCart: (state) => {
      state.items = [];
      persistCartItems(state.items);
    },
    toggleCart: (state) => {
      state.isOpen = !state.isOpen;
    },
    setCartOpen: (state, action: PayloadAction<boolean>) => {
      state.isOpen = action.payload;
    },
  },
});

export const {
  addToCart,
  removeFromCart,
  updateQuantity,
  clearCart,
  toggleCart,
  setCartOpen,
} = cartSlice.actions;

export default cartSlice.reducer;

export const selectCartItems = (state: { cart: CartState }) => state.cart.items;
export const selectCartTotal = (state: { cart: CartState }) =>
  state.cart.items.reduce((total, item) => total + (item.price - item.discount) * item.cartQuantity, 0);
export const selectCartCount = (state: { cart: CartState }) =>
  state.cart.items.reduce((count, item) => count + item.cartQuantity, 0);

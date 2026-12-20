import { useState } from 'react';

/** Boolean-Zustand, der in localStorage gehalten wird. */
export function useLocalStorageFlag(key: string): [boolean, (value: boolean) => void] {
  const [value, setValue] = useState(() => localStorage.getItem(key) === '1');
  const update = (next: boolean): void => {
    localStorage.setItem(key, next ? '1' : '0');
    setValue(next);
  };
  return [value, update];
}

import { useEffect, useMemo, useState } from 'react';
import { apiRequest } from '../../../shared/services/apiClient';
import { initialDrivers, initialEquipment } from '../data/adminDashboardData';

export function useAdminDashboard() {
  const [activePage, setActivePage] = useState('overview');
  const [equipment, setEquipment] = useState(initialEquipment);
  const [drivers, setDrivers] = useState(initialDrivers);
  const [query, setQuery] = useState('');
  const [modal, setModal] = useState(null);
  const [form, setForm] = useState({});
  const [categoryForm, setCategoryForm] = useState({
    name: '',
    description: '',
  });
  const [categories, setCategories] = useState([]);

  useEffect(() => {
    async function fetchInitialData() {
      try{
        const [equipmentData, categoryData] = await Promise.all([
          apiRequest('/equipment'),
          apiRequest('/categories'),
        ]);
        setEquipment(equipmentData);
        setCategories(categoryData);
      }catch(error){
        console.error("Failed to load data", error.message);
      }
    }
    fetchInitialData();
  }, []);

  const filteredEquipment = useMemo(
    () =>
      equipment.filter((item) =>
        `${item.name} ${item.sku} ${item.category}`
          .toLowerCase()
          .includes(query.toLowerCase()),
      ),
    [equipment, query],
  );

  const openEquipmentModal = (item) => {
    setForm(
      item || {
        name: '',
        category: 'Camera',
        sku: '',
        location: '',
        status: 'Available',
        quantity: 1,
        value: '$0',
      },
    );
    setModal('equipment');
  };

  const openCategoryModal = () => {
    setCategoryForm({
      name: '',
      description: '',
    });
    setModal('category');
  };

  const saveCategory = async (event) => {
    event.preventDefault();

    if (!categoryForm.name.trim()) return;

    try{
      const newCategory = await apiRequest('/categories', {
        method: 'POST',
        body: JSON.stringify(categoryForm),
      });

      setCategories(current => [...current, newCategory]);

      setCategoryForm({
        name: '',
        description: '',
      });

      setModal(null);

    } catch (error){
      alert(error.message);
    }
  };

  const saveEquipment = (event) => {
    event.preventDefault();
    if (!form.name.trim() || !form.sku.trim()) return;
    setEquipment((current) =>
      form.id
        ? current.map((item) =>
            item.id === form.id
              ? { ...form, quantity: Number(form.quantity) }
              : item,
          )
        : [
            { ...form, id: Date.now(), quantity: Number(form.quantity) },
            ...current,
          ],
    );
    setModal(null);
  };

  const saveDriver = (event) => {
    event.preventDefault();
    if (!form.name.trim()) return;
    const initials = form.name
      .split(' ')
      .map((part) => part[0])
      .join('')
      .slice(0, 2)
      .toUpperCase();
    setDrivers((current) => [
      ...current,
      {
        id: Date.now(),
        name: form.name,
        initials,
        route: 'Awaiting assignment',
        status: 'Available',
        time: 'Ready for dispatch',
        color: 'green',
      },
    ]);
    setModal(null);
  };

  return {
    activePage,
    setActivePage,
    equipment,
    setEquipment,
    drivers,
    query,
    setQuery,
    modal,
    setModal,
    form,
    setForm,
    categoryForm,
    setCategoryForm,
    categories,
    filteredEquipment,
    openEquipmentModal,
    openCategoryModal,
    saveCategory,
    saveEquipment,
    saveDriver,
  };
}

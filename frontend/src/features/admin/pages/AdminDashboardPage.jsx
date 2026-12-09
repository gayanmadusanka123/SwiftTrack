import './AdminDashboardPage.css';
import AdminPageHeading from '../components/AdminPageHeading';
import AdminPageContent from '../components/AdminPageContent';
import AdminSidebar from '../components/AdminSidebar';
import AdminTopbar from '../components/AdminTopbar';
import DashboardModal from '../components/DashboardModal';
import OverviewDashboard from '../components/OverviewDashboard';
import { useAdminDashboard } from '../hooks/useAdminDashboard';

function AdminDashboardPage() {
  const {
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
    filteredEquipment,
    openEquipmentModal,
    openCategoryModal,
    saveCategory,
    saveEquipment,
    saveDriver,
  } = useAdminDashboard();

  const openDriverModal = () => {
    setForm({ name: '' });
    setModal('driver');
  };

  return (
    <div className="admin-shell">
      <AdminSidebar activePage={activePage} onPageChange={setActivePage} />

      <main className="admin-main">
        <AdminTopbar query={query} onQueryChange={setQuery} />
        <div className="content">
          <AdminPageHeading activePage={activePage} onOpenCategory={openCategoryModal} onOpenEquipment={() => openEquipmentModal()} onAddDriver={openDriverModal} />

          <AdminPageContent activePage={activePage} equipment={equipment} drivers={drivers} filteredEquipment={filteredEquipment} onEditEquipment={openEquipmentModal} onPageChange={setActivePage} />

          <OverviewDashboard activePage={activePage} drivers={drivers} filteredEquipment={filteredEquipment} onPageChange={setActivePage} onEditEquipment={openEquipmentModal} onAddDriver={openDriverModal} />
        </div>
      </main>


      <DashboardModal modal={modal} form={form} setForm={setForm} setModal={setModal} setEquipment={setEquipment} categoryForm={categoryForm} setCategoryForm={setCategoryForm} saveDriver={saveDriver} saveCategory={saveCategory} saveEquipment={saveEquipment} />
    </div>
  );
}

export default AdminDashboardPage;

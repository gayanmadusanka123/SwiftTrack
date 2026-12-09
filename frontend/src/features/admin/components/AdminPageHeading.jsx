import { navItems } from '../data/adminDashboardData';
import Icon from './Icon';

export default function AdminPageHeading({ activePage, onOpenCategory, onOpenEquipment, onAddDriver }) {
  return (
          <div className="page-heading">
            <div>
              <p className="eyebrow">Monday, October 14, 2024</p>
              <h1>
                {activePage === 'overview' ? (
                  <>
                    Good morning, James <span>✦</span>
                  </>
                ) : (
                  navItems.find(([id]) => id === activePage)?.[1] || 'Settings'
                )}
              </h1>
              <p className="heading-subtitle">
                {activePage === 'overview'
                  ? 'Here’s what’s happening across your warehouse today.'
                  : `Manage your ${activePage === 'settings' ? 'workspace preferences' : activePage} from one place.`}
              </p>
            </div>
            {(activePage === 'overview' || activePage === 'inventory') && (
              <div className="button-group" style={{ display: 'flex', gap: '8px' }}>
                <button
                  className="primary-button"
                  onClick={onOpenCategory}
                >
                  <Icon name="plus" size={17} /> Add equipment Category
                </button>

                <button
                  className="primary-button"
                  onClick={() => onOpenEquipment()}
                >
                  <Icon name="plus" size={17} /> Add Equipments
                </button>
              </div>
            )}
            {activePage === 'drivers' && (
              <button
                className="primary-button"
                onClick={() => {
                  onAddDriver();
                }}
              >
                <Icon name="plus" size={17} /> Add driver
              </button>
            )}
          </div>
  );
}

import Icon from './Icon';

export default function AdminTopbar({ query, onQueryChange }) {
  return (
        <header className="topbar">
          <div className="mobile-brand">
            <span className="admin-brand-mark">S</span>
            <strong>
              swift<span>track</span>
            </strong>
          </div>
          <div className="topbar-actions">
            <label className="global-search">
              <Icon name="search" size={17} />
              <input
                placeholder="Search anything..."
                value={query}
                onChange={(event) => onQueryChange(event.target.value)}
              />
              <kbd>⌘ K</kbd>
            </label>
            <button className="icon-button notification">
              <Icon name="bell" size={19} />
              <i />
            </button>
            <div className="avatar avatar-green">JD</div>
          </div>
        </header>
  );
}

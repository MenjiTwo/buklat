(() => {
  'use strict';

  const state = {
    activeTab: 'catalog',
    catalogView: 'shelf',
    selectedCategoryId: 0,
    quickFilter: 'all',
    circulationStatus: 'All',
    categories: [],
    allResources: [],
    resources: [],
    members: [],
    circulation: [],
    summary: null,
    pendingDelete: null
  };

  // ---------- Utility Helpers ----------
  function $(id) {
    return document.getElementById(id);
  }

  function escapeHtml(value) {
    if (value === null || value === undefined) return '';
    return String(value)
      .replace(/&/g, '&amp;')
      .replace(/</g, '&lt;')
      .replace(/>/g, '&gt;')
      .replace(/"/g, '&quot;')
      .replace(/'/g, '&#39;');
  }

  function formatDate(iso) {
    if (!iso) return '—';
    const d = new Date(iso);
    if (Number.isNaN(d.getTime())) return '—';
    return d.toLocaleDateString('en-US', { year: 'numeric', month: 'short', day: 'numeric' });
  }

  function toDateInputValue(dateObj) {
    const year = dateObj.getFullYear();
    const month = String(dateObj.getMonth() + 1).padStart(2, '0');
    const day = String(dateObj.getDate()).padStart(2, '0');
    return `${year}-${month}-${day}`;
  }

  function addDaysToToday(days) {
    const d = new Date();
    d.setDate(d.getDate() + (Number(days) || 7));
    return toDateInputValue(d);
  }

  let bannerTimer = null;
  function showBanner(message, type = 'success') {
    const el = $('feedbackBanner');
    el.className = `feedback-banner ${type}`;
    el.innerHTML = `<span>${escapeHtml(message)}</span><button type="button" class="ol-text-link" id="dismissBannerBtn">Dismiss</button>`;
    el.classList.remove('hidden');
    $('dismissBannerBtn').addEventListener('click', () => el.classList.add('hidden'));

    clearTimeout(bannerTimer);
    bannerTimer = setTimeout(() => el.classList.add('hidden'), 5000);
  }

  function showInlineError(elementId, message) {
    const el = $(elementId);
    if (!message) {
      el.textContent = '';
      el.classList.add('hidden');
      return;
    }
    el.textContent = message;
    el.classList.remove('hidden');
  }

  async function apiRequest(url, options = {}) {
    const response = await fetch(url, {
      headers: { 'Content-Type': 'application/json', ...(options.headers || {}) },
      ...options
    });

    if (response.status === 204) {
      return null;
    }

    let data = null;
    const text = await response.text();
    if (text) {
      try {
        data = JSON.parse(text);
      } catch {
        data = { error: text };
      }
    }

    if (!response.ok) {
      const errMessage = (data && (data.error || data.title)) || `Request failed (${response.status})`;
      throw new Error(errMessage);
    }

    return data;
  }

  function openModal(modalId) {
    $(modalId).classList.remove('hidden');
  }

  function closeModal(modalId) {
    $(modalId).classList.add('hidden');
  }

  // ---------- Tab Navigation ----------
  function switchTab(tabName) {
    state.activeTab = tabName;
    document.querySelectorAll('.subnav-item').forEach(btn => {
      btn.classList.toggle('active', btn.dataset.tab === tabName);
    });
    document.querySelectorAll('.tab-section').forEach(sec => {
      sec.classList.toggle('hidden', sec.id !== `tab-${tabName}`);
    });
    $('globalSearchScope').value = tabName;
    if (tabName === 'catalog') {
      requestAnimationFrame(positionShelfCaret);
    }
  }

  function setCatalogView(mode) {
    state.catalogView = mode;
    $('btnViewShelf').classList.toggle('active', mode === 'shelf');
    $('btnViewTable').classList.toggle('active', mode === 'table');
    $('catalogShelfView').classList.toggle('hidden', mode !== 'shelf');
    $('catalogTableView').classList.toggle('hidden', mode !== 'table');
  }

  // ---------- Data Loading ----------
  async function loadSummary() {
    const summary = await apiRequest('/api/dashboard/summary');
    state.summary = summary;

    $('topBarSummary').textContent = `${summary.totalTitles} titles \u00B7 ${summary.availableCopies} copies on shelf \u00B7 ${summary.activeLoans} checked out`;
    $('welcomeCatalogStats').textContent = `${summary.totalTitles} cataloged titles (${summary.availableCopies} of ${summary.totalCopies} copies available across ${summary.totalCategories} subjects)`;
    $('welcomeCirculationStats').textContent = `${summary.activeLoans} active loan${summary.activeLoans === 1 ? '' : 's'} (${summary.overdueLoans} overdue) and ${summary.returnedLoans} returned record${summary.returnedLoans === 1 ? '' : 's'}`;
    $('welcomeMemberStats').textContent = `${summary.activeMembers} active borrower${summary.activeMembers === 1 ? '' : 's'} out of ${summary.totalMembers} registered library members`;
  }

  async function loadCategories() {
    const q = $('categorySearch').value.trim();
    const params = new URLSearchParams();
    if (q) params.set('q', q);
    const data = await apiRequest(`/api/categories${params.toString() ? '?' + params : ''}`);
    state.categories = data;
    renderSubjectStacks();
    renderCategoriesTable();
    populateResourceCategorySelect();
  }

  async function loadAllResourcesForStacks() {
    state.allResources = await apiRequest('/api/resources');
  }

  async function loadResources() {
    const q = $('catalogSearch').value.trim();
    const type = $('catalogTypeFilter').value;
    const availableOnly = $('catalogAvailableOnly').checked;

    const params = new URLSearchParams();
    if (q) params.set('q', q);
    if (state.selectedCategoryId > 0) params.set('categoryId', String(state.selectedCategoryId));
    if (type && type !== 'All') params.set('type', type);
    if (availableOnly) params.set('availableOnly', 'true');

    const data = await apiRequest(`/api/resources${params.toString() ? '?' + params : ''}`);
    state.resources = data;
    renderCatalog();
  }

  async function loadMembers() {
    const q = $('memberSearch').value.trim();
    const memberType = $('memberTypeFilter').value;
    const status = $('memberStatusFilter').value;

    const params = new URLSearchParams();
    if (q) params.set('q', q);
    if (memberType && memberType !== 'All') params.set('memberType', memberType);
    if (status && status !== 'All') params.set('status', status);

    const data = await apiRequest(`/api/members${params.toString() ? '?' + params : ''}`);
    state.members = data;
    renderMembersTable();
  }

  async function loadCirculation() {
    const q = $('circulationSearch').value.trim();
    const params = new URLSearchParams();
    if (q) params.set('q', q);
    if (state.circulationStatus && state.circulationStatus !== 'All') {
      params.set('status', state.circulationStatus);
    }

    const data = await apiRequest(`/api/circulation${params.toString() ? '?' + params : ''}`);
    state.circulation = data;
    renderCirculationTable();
  }

  async function loadDeskDropdowns() {
    const [allMembers, availableResources] = await Promise.all([
      apiRequest('/api/members?status=Active'),
      apiRequest('/api/resources?availableOnly=true')
    ]);

    const memberOptions = allMembers.length
      ? allMembers.map(m =>
          `<option value="${m.id}">${escapeHtml(m.fullName)} (${escapeHtml(m.memberCode)} — ${m.activeLoans}/${m.maxBorrowLimit} loans)</option>`
        ).join('')
      : '<option value="">No active members available</option>';

    const resourceOptions = availableResources.length
      ? availableResources.map(r =>
          `<option value="${r.id}" data-loan-days="${r.defaultLoanDays}">${escapeHtml(r.title)} [${escapeHtml(r.callNumber)}] (${r.availableCopies} avail.)</option>`
        ).join('')
      : '<option value="">No available resources on shelf</option>';

    const prevDeskMem = $('deskMemberSelect').value;
    const prevDeskRes = $('deskResourceSelect').value;

    $('deskMemberSelect').innerHTML = memberOptions;
    $('deskResourceSelect').innerHTML = resourceOptions;
    $('qbMemberSelect').innerHTML = memberOptions;
    $('qbResourceSelect').innerHTML = resourceOptions;

    if (prevDeskMem && allMembers.some(m => String(m.id) === prevDeskMem)) {
      $('deskMemberSelect').value = prevDeskMem;
    }
    if (prevDeskRes && availableResources.some(r => String(r.id) === prevDeskRes)) {
      $('deskResourceSelect').value = prevDeskRes;
    }

    syncDueDateFromSelect('deskResourceSelect', 'deskDueDate');
  }

  function syncDueDateFromSelect(selectId, dateInputId) {
    const select = $(selectId);
    const opt = select.options[select.selectedIndex];
    const days = opt ? Number(opt.dataset.loanDays || 7) : 7;
    $(dateInputId).value = addDaysToToday(days);
  }

  async function refreshAll() {
    try {
      await loadAllResourcesForStacks();
      await Promise.all([
        loadSummary(),
        loadCategories(),
        loadResources(),
        loadMembers(),
        loadCirculation(),
        loadDeskDropdowns()
      ]);
    } catch (err) {
      showBanner(`Unable to load library data: ${err.message}`, 'error');
    }
  }

  // ---------- 2010s Vintage Book Jacket Renderer ----------
  function renderBookJacketHtml(item) {
    const color = escapeHtml(item.coverColor || '#24476B');
    const title = escapeHtml(item.title);
    const author = escapeHtml(item.authorOrCreator);
    const code = escapeHtml(item.categoryCode || 'CAT');
    const year = item.publicationYear ? String(item.publicationYear) : '';
    const callShort = escapeHtml((item.callNumber || '').split(' ')[0]);
    const styleIdx = Math.abs(Number(item.id) || 0) % 6;

    if (styleIdx === 0) {
      // Classic cloth with cream pasted title plate
      return `
        <div class="book-jacket jacket-classic-cloth" style="background: linear-gradient(160deg, ${color} 0%, #192638 100%);" data-detail-res="${item.id}" title="Click for catalog details">
          <div class="jacket-plate">
            <div class="jacket-title">${title}</div>
          </div>
          <div>
            <div class="jacket-author">${author}</div>
            <div class="jacket-kicker">${code}${year ? ' \u00B7 ' + year : ''}</div>
          </div>
        </div>
      `;
    }

    if (styleIdx === 1) {
      // Vintage literary split cover (like The Jungle in Open Library)
      return `
        <div class="book-jacket jacket-literary-split" data-detail-res="${item.id}" title="Click for catalog details">
          <div class="jacket-literary-top" style="background-color: ${color}; color: #fff8ea;">
            <div class="jacket-kicker">${author}</div>
            <div class="jacket-title">${title}</div>
          </div>
          <div class="jacket-literary-bottom">
            <div class="jacket-kicker">${escapeHtml(item.callNumber)}</div>
            <div>${escapeHtml(item.resourceType)}${year ? ' \u00B7 ' + year : ''}</div>
          </div>
        </div>
      `;
    }

    if (styleIdx === 2) {
      // Framed cream classic paper edition (like Fascination / Inferno)
      return `
        <div class="book-jacket jacket-vintage-cream" data-detail-res="${item.id}" title="Click for catalog details">
          <div class="jacket-kicker">${code} EDITION</div>
          <div class="jacket-title">${title}</div>
          <div class="jacket-author">${author}</div>
        </div>
      `;
    }

    if (styleIdx === 3) {
      // Dark archive folio with miniature orange library call-number sticker (like Dr. Jekyll)
      return `
        <div class="book-jacket jacket-archive-folio" style="background-color: ${color};" data-detail-res="${item.id}" title="Click for catalog details">
          <div class="jacket-kicker">${author}</div>
          <div class="jacket-title">${title}</div>
          <div class="jacket-kicker">${year || escapeHtml(item.resourceType)}</div>
          <span class="library-sticker">${callShort}</span>
        </div>
      `;
    }

    if (styleIdx === 4) {
      // Horizon edition with dark bottom title band (like Around the World in Eighty Days)
      return `
        <div class="book-jacket jacket-horizon" data-detail-res="${item.id}" title="Click for catalog details">
          <div class="jacket-horizon-art" style="background: linear-gradient(180deg, #9eb4be 0%, ${color} 100%);">
            <div class="jacket-kicker">${code}</div>
            <div class="jacket-kicker">${escapeHtml(item.resourceType)}</div>
          </div>
          <div class="jacket-horizon-bar">
            <div class="jacket-title">${title}</div>
            <div class="jacket-author" style="margin-top:3px; color:#d8d5cc;">${author}</div>
          </div>
        </div>
      `;
    }

    // Ivory academic edition with top color accent band
    return `
      <div class="book-jacket jacket-academic-ivory" data-detail-res="${item.id}" title="Click for catalog details">
        <div class="jacket-academic-band" style="background-color: ${color};"></div>
        <div class="jacket-academic-body">
          <div class="jacket-kicker">${escapeHtml(item.callNumber)}</div>
          <div class="jacket-title">${title}</div>
          <div class="jacket-author">${author}${year ? ' (' + year + ')' : ''}</div>
        </div>
        <span class="library-sticker">${code}</span>
      </div>
    `;
  }

  // ---------- "Browse the stacks" Fanned 3-Book Category Strip ----------
  function renderMiniFan(sampleItems, fallbackColor) {
    const palette = [fallbackColor || '#24476B', '#6E4E2E', '#3B5949'];
    const picks = [
      sampleItems[1] || null,
      sampleItems[0] || null,
      sampleItems[2] || null
    ];

    const leftTitle = picks[0] ? escapeHtml(picks[0].title.slice(0, 22)) : 'Catalog';
    const centerTitle = picks[1] ? escapeHtml(picks[1].title.slice(0, 26)) : 'Buklat';
    const rightTitle = picks[2] ? escapeHtml(picks[2].title.slice(0, 22)) : 'Archive';

    const leftColor = picks[0]?.coverColor || palette[1];
    const centerColor = picks[1]?.coverColor || palette[0];
    const rightColor = picks[2]?.coverColor || palette[2];

    return `
      <div class="stack-fan" aria-hidden="true">
        <div class="mini-book mini-book-left mini-book-cream"><span>${leftTitle}</span></div>
        <div class="mini-book mini-book-right" style="background-color:${escapeHtml(rightColor)};"><span>${rightTitle}</span></div>
        <div class="mini-book mini-book-center" style="background-color:${escapeHtml(centerColor)};"><span>${centerTitle}</span></div>
      </div>
    `;
  }

  function renderSubjectStacks() {
    const strip = $('subjectStacksStrip');
    const totalCount = state.allResources.length;

    const cards = [
      {
        id: 0,
        label: 'Featured',
        count: totalCount,
        samples: state.allResources.slice(0, 3),
        color: '#24476B'
      },
      ...state.categories.map((cat, idx) => {
        const items = state.allResources.filter(r => r.categoryId === cat.id);
        const colors = ['#24476B', '#7A2E2A', '#3B5949', '#6E4E2E', '#5C3D52', '#2E5A6B'];
        return {
          id: cat.id,
          label: cat.name.length > 18 ? cat.code + ' \u00B7 ' + cat.name.split('&')[0].trim() : cat.name,
          fullName: cat.name,
          count: cat.resourceCount,
          samples: items.slice(0, 3),
          color: colors[idx % colors.length]
        };
      })
    ];

    strip.innerHTML = cards.map(card => `
      <button type="button" class="stack-card ${state.selectedCategoryId === card.id ? 'active' : ''}" data-cat-id="${card.id}" role="tab" aria-selected="${state.selectedCategoryId === card.id}">
        ${renderMiniFan(card.samples, card.color)}
        <span class="stack-card-label">${escapeHtml(card.label)}</span>
        <span class="stack-card-count">${card.count} title${card.count === 1 ? '' : 's'}</span>
      </button>
    `).join('');

    strip.querySelectorAll('.stack-card').forEach(btn => {
      btn.addEventListener('click', () => {
        state.selectedCategoryId = Number(btn.dataset.catId);
        renderSubjectStacks();
        updateActiveStackHeading();
        loadResources();
      });
    });

    updateActiveStackHeading();
    requestAnimationFrame(positionShelfCaret);
  }

  function updateActiveStackHeading() {
    if (state.selectedCategoryId === 0) {
      $('activeStackTitle').textContent = 'Featured';
    } else {
      const cat = state.categories.find(c => c.id === state.selectedCategoryId);
      $('activeStackTitle').textContent = cat ? cat.name : 'Featured';
    }
  }

  function positionShelfCaret() {
    const caret = $('shelfCaret');
    const panel = $('activeShelfPanel');
    const activeCard = document.querySelector('.stack-card.active');
    if (!caret || !panel || !activeCard) return;

    const panelRect = panel.getBoundingClientRect();
    const cardRect = activeCard.getBoundingClientRect();
    const centerX = (cardRect.left - panelRect.left) + (cardRect.width / 2) - 8;
    const clamped = Math.max(24, Math.min(panelRect.width - 42, centerX));
    caret.style.left = `${Math.round(clamped)}px`;
  }

  // ---------- Render Catalog Carousels & Table ----------
  function renderBookTile(item) {
    const canBorrow = item.availableCopies > 0;
    const btnText = canBorrow ? 'Borrow' : 'Checked Out';
    const copyClass = canBorrow ? 'copies-ok' : 'copies-out';
    const copyText = `${item.availableCopies}/${item.totalCopies} avail.`;

    return `
      <div class="book-tile">
        ${renderBookJacketHtml(item)}
        <button type="button" class="btn-glossy book-tile-btn" data-borrow-res="${item.id}" ${canBorrow ? '' : 'disabled'}>
          ${btnText}
        </button>
        <div class="book-tile-caption">
          <span class="${copyClass}">${copyText}</span>
          <button type="button" class="ol-text-link" data-edit-res="${item.id}">Edit</button>
        </div>
      </div>
    `;
  }

  function renderCatalog() {
    $('catalogCountLabel').textContent = String(state.resources.length);
    const primaryTrack = $('primaryBookTrack');
    const recentTrack = $('recentBookTrack');
    const secondarySection = $('secondaryShelfSection');
    const tableBody = $('catalogTableBody');

    const activeCategory = state.categories.find(c => c.id === state.selectedCategoryId);
    $('primaryShelfLabel').textContent = activeCategory
      ? `In ${activeCategory.name}`
      : 'Trending & Available Resources';

    if (state.resources.length === 0) {
      primaryTrack.innerHTML = '<div class="empty-message">No resources matched your current subject or filter criteria.</div>';
      secondarySection.classList.add('hidden');
      tableBody.innerHTML = '<tr><td colspan="7" class="empty-message">No catalog records found.</td></tr>';
      return;
    }

    primaryTrack.innerHTML = state.resources.map(renderBookTile).join('');

    // Second shelf ("What's new in the catalog") sorted newest first when viewing Featured or multi-item stacks
    const newestItems = [...state.resources]
      .sort((a, b) => new Date(b.createdAt) - new Date(a.createdAt));

    if (newestItems.length >= 2) {
      secondarySection.classList.remove('hidden');
      recentTrack.innerHTML = newestItems.map(renderBookTile).join('');
    } else {
      secondarySection.classList.add('hidden');
    }

    tableBody.innerHTML = state.resources.map(item => {
      const canBorrow = item.availableCopies > 0;
      return `
        <tr>
          <td class="mono">${escapeHtml(item.callNumber)}</td>
          <td>
            <div class="cell-title"><button type="button" class="ol-text-link" data-detail-res="${item.id}">${escapeHtml(item.title)}</button></div>
            <div class="cell-sub">${escapeHtml(item.authorOrCreator)}${item.publicationYear ? ` (${item.publicationYear})` : ''}${item.isbnOrAssetCode ? ` &middot; ${escapeHtml(item.isbnOrAssetCode)}` : ''}</div>
          </td>
          <td><span class="mono">${escapeHtml(item.categoryCode)}</span> ${escapeHtml(item.categoryName)}</td>
          <td>${escapeHtml(item.resourceType)}</td>
          <td>${escapeHtml(item.shelfLocation)}</td>
          <td class="${canBorrow ? 'copies-ok' : 'copies-out'}">${item.availableCopies} / ${item.totalCopies}</td>
          <td class="col-actions">
            <button type="button" class="btn-glossy btn-glossy-sm" data-borrow-res="${item.id}" ${canBorrow ? '' : 'disabled'}>Borrow</button>
            <button type="button" class="ol-text-link" data-edit-res="${item.id}">Edit</button>
            <button type="button" class="ol-text-link danger" data-delete-res="${item.id}">Delete</button>
          </td>
        </tr>
      `;
    }).join('');

    bindResourceActionButtons(primaryTrack);
    bindResourceActionButtons(recentTrack);
    bindResourceActionButtons(tableBody);
  }

  function bindResourceActionButtons(container) {
    container.querySelectorAll('[data-detail-res]').forEach(el => {
      el.addEventListener('click', () => openBookDetailModal(Number(el.dataset.detailRes)));
    });
    container.querySelectorAll('[data-borrow-res]').forEach(btn => {
      btn.addEventListener('click', () => openQuickBorrowModal({ resourceId: Number(btn.dataset.borrowRes) }));
    });
    container.querySelectorAll('[data-edit-res]').forEach(btn => {
      btn.addEventListener('click', () => openResourceModal(Number(btn.dataset.editRes)));
    });
    container.querySelectorAll('[data-delete-res]').forEach(btn => {
      btn.addEventListener('click', () => {
        const res = state.resources.find(r => r.id === Number(btn.dataset.deleteRes))
          || state.allResources.find(r => r.id === Number(btn.dataset.deleteRes));
        if (res) {
          openDeleteModal('resource', res.id, `Delete resource "${res.title}" (${res.callNumber}) from the catalog?`);
        }
      });
    });
  }

  function openBookDetailModal(resourceId) {
    const item = state.resources.find(r => r.id === resourceId)
      || state.allResources.find(r => r.id === resourceId);
    if (!item) return;

    const canBorrow = item.availableCopies > 0;
    $('bookDetailTitle').textContent = `Catalog Record \u2014 ${item.callNumber}`;
    $('bookDetailContent').innerHTML = `
      <div class="detail-layout">
        <div style="flex-shrink:0;">
          ${renderBookJacketHtml(item)}
        </div>
        <div style="flex:1; min-width:0;">
          <h3 class="detail-title">${escapeHtml(item.title)}</h3>
          <div class="detail-author">by ${escapeHtml(item.authorOrCreator)}${item.publicationYear ? ` (${item.publicationYear})` : ''}</div>
          <ul class="detail-meta-list">
            <li><span class="detail-meta-key">Call Number</span><span class="mono">${escapeHtml(item.callNumber)}</span></li>
            <li><span class="detail-meta-key">Subject Stack</span><span>${escapeHtml(item.categoryCode)} &mdash; ${escapeHtml(item.categoryName)} (${item.defaultLoanDays}-day loan)</span></li>
            <li><span class="detail-meta-key">Format / Type</span><span>${escapeHtml(item.resourceType)}</span></li>
            <li><span class="detail-meta-key">ISBN / Asset</span><span class="mono">${escapeHtml(item.isbnOrAssetCode || '—')}</span></li>
            <li><span class="detail-meta-key">Shelf Location</span><span>${escapeHtml(item.shelfLocation)}</span></li>
            <li><span class="detail-meta-key">Availability</span><span class="${canBorrow ? 'copies-ok' : 'copies-out'}">${item.availableCopies} of ${item.totalCopies} copies available on shelf</span></li>
          </ul>
          ${item.summary ? `<p class="detail-summary">${escapeHtml(item.summary)}</p>` : ''}
        </div>
      </div>
      <div class="modal-footer">
        <button type="button" class="ol-text-link danger" id="detailDeleteBtn" style="margin-right:auto;">Delete Resource</button>
        <button type="button" class="btn-classic" id="detailEditBtn">Edit Record</button>
        <button type="button" class="btn-glossy" id="detailBorrowBtn" ${canBorrow ? '' : 'disabled'}>${canBorrow ? 'Borrow Copy' : 'Checked Out'}</button>
      </div>
    `;

    $('detailBorrowBtn').addEventListener('click', () => {
      closeModal('bookDetailModal');
      openQuickBorrowModal({ resourceId: item.id });
    });
    $('detailEditBtn').addEventListener('click', () => {
      closeModal('bookDetailModal');
      openResourceModal(item.id);
    });
    $('detailDeleteBtn').addEventListener('click', () => {
      closeModal('bookDetailModal');
      openDeleteModal('resource', item.id, `Delete resource "${item.title}" (${item.callNumber}) from the catalog?`);
    });

    openModal('bookDetailModal');
  }

  // ---------- Render Categories Table ----------
  function renderCategoriesTable() {
    $('categoryCountLabel').textContent = `${state.categories.length} categor${state.categories.length === 1 ? 'y' : 'ies'}`;
    const tbody = $('categoriesTableBody');

    if (state.categories.length === 0) {
      tbody.innerHTML = '<tr><td colspan="7" class="empty-message">No resource categories found.</td></tr>';
      return;
    }

    tbody.innerHTML = state.categories.map(cat => `
      <tr>
        <td class="mono cell-title nowrap">${escapeHtml(cat.code)}</td>
        <td class="cell-title">${escapeHtml(cat.name)}</td>
        <td>${escapeHtml(cat.description || '—')}</td>
        <td class="nowrap">${cat.defaultLoanDays} day${cat.defaultLoanDays === 1 ? '' : 's'}</td>
        <td class="nowrap">${cat.resourceCount}</td>
        <td class="nowrap">${cat.availableCopies} / ${cat.totalCopies}</td>
        <td class="col-actions">
          <button type="button" class="ol-text-link" data-browse-cat="${cat.id}">View Stack</button>
          &nbsp;
          <button type="button" class="ol-text-link" data-edit-cat="${cat.id}">Edit</button>
          &nbsp;
          <button type="button" class="ol-text-link danger" data-delete-cat="${cat.id}">Delete</button>
        </td>
      </tr>
    `).join('');

    tbody.querySelectorAll('[data-browse-cat]').forEach(btn => {
      btn.addEventListener('click', () => {
        state.selectedCategoryId = Number(btn.dataset.browseCat);
        switchTab('catalog');
        renderSubjectStacks();
        loadResources();
      });
    });
    tbody.querySelectorAll('[data-edit-cat]').forEach(btn => {
      btn.addEventListener('click', () => openCategoryModal(Number(btn.dataset.editCat)));
    });
    tbody.querySelectorAll('[data-delete-cat]').forEach(btn => {
      btn.addEventListener('click', () => {
        const cat = state.categories.find(c => c.id === Number(btn.dataset.deleteCat));
        if (cat) {
          openDeleteModal('category', cat.id, `Delete category "${cat.name}" (${cat.code})? Categories that still hold catalog items cannot be deleted.`);
        }
      });
    });
  }

  function populateResourceCategorySelect() {
    const select = $('resCategoryId');
    const prev = select.value;
    select.innerHTML = state.categories.map(c =>
      `<option value="${c.id}">${escapeHtml(c.code)} — ${escapeHtml(c.name)} (${c.defaultLoanDays}d loan)</option>`
    ).join('');
    if (prev && state.categories.some(c => String(c.id) === prev)) {
      select.value = prev;
    }
  }

  // ---------- Render Members Table ----------
  function renderMembersTable() {
    $('memberCountLabel').textContent = `${state.members.length} member${state.members.length === 1 ? '' : 's'}`;
    const tbody = $('membersTableBody');

    if (state.members.length === 0) {
      tbody.innerHTML = '<tr><td colspan="7" class="empty-message">No library members matched your filter criteria.</td></tr>';
      return;
    }

    tbody.innerHTML = state.members.map(m => {
      const statusClass = `status-${m.status.toLowerCase()}`;
      const canBorrow = m.status === 'Active' && m.activeLoans < m.maxBorrowLimit;
      const overdueNote = m.overdueLoans > 0
        ? `<div class="cell-sub" style="color: var(--red-ink); font-weight: 600;">${m.overdueLoans} overdue</div>`
        : '';

      return `
        <tr>
          <td class="mono cell-title nowrap">${escapeHtml(m.memberCode)}</td>
          <td>
            <div class="cell-title">${escapeHtml(m.fullName)}</div>
            <div class="cell-sub">${escapeHtml(m.email)}${m.phone ? ` &middot; ${escapeHtml(m.phone)}` : ''}</div>
          </td>
          <td>${escapeHtml(m.department)}</td>
          <td class="nowrap">${escapeHtml(m.memberType)}</td>
          <td class="nowrap"><span class="status-text ${statusClass}">${escapeHtml(m.status)}</span></td>
          <td class="nowrap">
            <span>${m.activeLoans} / ${m.maxBorrowLimit}</span>
            ${overdueNote}
          </td>
          <td class="col-actions">
            <button type="button" class="btn-classic btn-classic-sm" data-borrow-mem="${m.id}" ${canBorrow ? '' : 'disabled'}>Check Out</button>
            &nbsp;
            <button type="button" class="ol-text-link" data-edit-mem="${m.id}">Edit</button>
            &nbsp;
            <button type="button" class="ol-text-link danger" data-delete-mem="${m.id}">Delete</button>
          </td>
        </tr>
      `;
    }).join('');

    tbody.querySelectorAll('[data-borrow-mem]').forEach(btn => {
      btn.addEventListener('click', () => openQuickBorrowModal({ memberId: Number(btn.dataset.borrowMem) }));
    });
    tbody.querySelectorAll('[data-edit-mem]').forEach(btn => {
      btn.addEventListener('click', () => openMemberModal(Number(btn.dataset.editMem)));
    });
    tbody.querySelectorAll('[data-delete-mem]').forEach(btn => {
      btn.addEventListener('click', () => {
        const mem = state.members.find(m => m.id === Number(btn.dataset.deleteMem));
        if (mem) {
          openDeleteModal('member', mem.id, `Delete library member "${mem.fullName}" (${mem.memberCode})?`);
        }
      });
    });
  }

  // ---------- Render Circulation Table ----------
  function renderCirculationTable() {
    $('circulationCountLabel').textContent = `${state.circulation.length} record${state.circulation.length === 1 ? '' : 's'}`;
    const tbody = $('circulationTableBody');

    if (state.circulation.length === 0) {
      tbody.innerHTML = '<tr><td colspan="9" class="empty-message">No circulation records found for this filter.</td></tr>';
      return;
    }

    tbody.innerHTML = state.circulation.map(log => {
      const statusClass = `status-${log.status.toLowerCase()}`;
      const isOpen = log.status === 'Borrowed' || log.status === 'Overdue';
      const dueExtra = log.isOverdue
        ? `<div class="cell-sub" style="color: var(--red-ink); font-weight: 700;">${log.daysOverdue} day${log.daysOverdue === 1 ? '' : 's'} late</div>`
        : '';
      const condNotes = [
        log.conditionOnReturn ? `Condition: ${log.conditionOnReturn}` : '',
        log.notes || ''
      ].filter(Boolean).join(' — ');

      return `
        <tr>
          <td class="mono cell-title nowrap">${escapeHtml(log.referenceNumber)}</td>
          <td>
            <div class="cell-title">${escapeHtml(log.resourceTitle)}</div>
            <div class="cell-sub mono">${escapeHtml(log.resourceCallNumber)}</div>
          </td>
          <td>
            <div class="cell-title">${escapeHtml(log.memberName)}</div>
            <div class="cell-sub mono nowrap">${escapeHtml(log.memberCode)}</div>
          </td>
          <td class="nowrap">${formatDate(log.borrowedAt)}</td>
          <td class="nowrap">${formatDate(log.dueDate)}${dueExtra}</td>
          <td class="nowrap">${formatDate(log.returnedAt)}</td>
          <td class="nowrap"><span class="status-text ${statusClass}">${escapeHtml(log.status)}</span></td>
          <td>${escapeHtml(condNotes || '—')}</td>
          <td class="col-actions">
            ${isOpen ? `<button type="button" class="btn-glossy btn-glossy-sm" data-return-log="${log.id}">Return</button>&nbsp;` : ''}
            <button type="button" class="ol-text-link" data-edit-log="${log.id}">Edit</button>
            &nbsp;
            <button type="button" class="ol-text-link danger" data-delete-log="${log.id}">Delete</button>
          </td>
        </tr>
      `;
    }).join('');

    tbody.querySelectorAll('[data-return-log]').forEach(btn => {
      btn.addEventListener('click', () => openReturnModal(Number(btn.dataset.returnLog)));
    });
    tbody.querySelectorAll('[data-edit-log]').forEach(btn => {
      btn.addEventListener('click', () => openEditLogModal(Number(btn.dataset.editLog)));
    });
    tbody.querySelectorAll('[data-delete-log]').forEach(btn => {
      btn.addEventListener('click', () => {
        const log = state.circulation.find(l => l.id === Number(btn.dataset.deleteLog));
        if (log) {
          const note = (log.status === 'Borrowed' || log.status === 'Overdue')
            ? ' Deleting an active loan will restore 1 copy to the shelf.'
            : '';
          openDeleteModal('circulation', log.id, `Delete circulation log ${log.referenceNumber} (${log.resourceTitle})?${note}`);
        }
      });
    });
  }

  // ---------- Modals: Category ----------
  function openCategoryModal(categoryId = null) {
    showInlineError('categoryFormError', '');
    if (categoryId) {
      const cat = state.categories.find(c => c.id === categoryId);
      if (!cat) return;
      $('categoryModalTitle').textContent = `Edit Category (${cat.code})`;
      $('catId').value = cat.id;
      $('catCode').value = cat.code;
      $('catName').value = cat.name;
      $('catDescription').value = cat.description || '';
      $('catLoanDays').value = cat.defaultLoanDays;
      $('catSubmitBtn').textContent = 'Update Category';
    } else {
      $('categoryModalTitle').textContent = 'Add Resource Category';
      $('catId').value = '';
      $('categoryForm').reset();
      $('catLoanDays').value = 7;
      $('catSubmitBtn').textContent = 'Save Category';
    }
    openModal('categoryModal');
  }

  async function handleCategorySubmit(e) {
    e.preventDefault();
    showInlineError('categoryFormError', '');

    const id = $('catId').value;
    const payload = {
      code: $('catCode').value.trim(),
      name: $('catName').value.trim(),
      description: $('catDescription').value.trim() || null,
      defaultLoanDays: Number($('catLoanDays').value)
    };

    try {
      if (id) {
        await apiRequest(`/api/categories/${id}`, { method: 'PUT', body: JSON.stringify(payload) });
        showBanner(`Category "${payload.name}" updated.`);
      } else {
        await apiRequest('/api/categories', { method: 'POST', body: JSON.stringify(payload) });
        showBanner(`Category "${payload.name}" created.`);
      }
      closeModal('categoryModal');
      await refreshAll();
    } catch (err) {
      showInlineError('categoryFormError', err.message);
    }
  }

  // ---------- Modals: Resource ----------
  function openResourceModal(resourceId = null) {
    showInlineError('resourceFormError', '');
    populateResourceCategorySelect();

    if (resourceId) {
      const res = state.resources.find(r => r.id === resourceId)
        || state.allResources.find(r => r.id === resourceId);
      if (!res) return;
      $('resourceModalTitle').textContent = 'Edit Catalog Resource';
      $('resId').value = res.id;
      $('resCallNumber').value = res.callNumber;
      $('resCategoryId').value = res.categoryId;
      $('resTitle').value = res.title;
      $('resAuthor').value = res.authorOrCreator;
      $('resIsbn').value = res.isbnOrAssetCode || '';
      $('resType').value = res.resourceType;
      $('resYear').value = res.publicationYear || '';
      $('resTotalCopies').value = res.totalCopies;
      $('resShelf').value = res.shelfLocation;
      $('resCoverColor').value = res.coverColor || '#24476B';
      $('resSummary').value = res.summary || '';
      $('resSubmitBtn').textContent = 'Update Resource';
    } else {
      $('resourceModalTitle').textContent = 'Add Catalog Resource';
      $('resId').value = '';
      $('resourceForm').reset();
      $('resTotalCopies').value = 1;
      $('resShelf').value = 'Main Stacks - A1';
      $('resSubmitBtn').textContent = 'Save Resource';
    }
    openModal('resourceModal');
  }

  async function handleResourceSubmit(e) {
    e.preventDefault();
    showInlineError('resourceFormError', '');

    const id = $('resId').value;
    const yearRaw = $('resYear').value.trim();
    const payload = {
      callNumber: $('resCallNumber').value.trim(),
      title: $('resTitle').value.trim(),
      authorOrCreator: $('resAuthor').value.trim(),
      isbnOrAssetCode: $('resIsbn').value.trim() || null,
      resourceType: $('resType').value,
      publicationYear: yearRaw ? Number(yearRaw) : null,
      shelfLocation: $('resShelf').value.trim(),
      totalCopies: Number($('resTotalCopies').value),
      summary: $('resSummary').value.trim() || null,
      coverColor: $('resCoverColor').value,
      categoryId: Number($('resCategoryId').value)
    };

    try {
      if (id) {
        await apiRequest(`/api/resources/${id}`, { method: 'PUT', body: JSON.stringify(payload) });
        showBanner(`Catalog item "${payload.title}" updated.`);
      } else {
        await apiRequest('/api/resources', { method: 'POST', body: JSON.stringify(payload) });
        showBanner(`Catalog item "${payload.title}" added.`);
      }
      closeModal('resourceModal');
      await refreshAll();
    } catch (err) {
      showInlineError('resourceFormError', err.message);
    }
  }

  // ---------- Modals: Member ----------
  function openMemberModal(memberId = null) {
    showInlineError('memberFormError', '');
    if (memberId) {
      const m = state.members.find(x => x.id === memberId);
      if (!m) return;
      $('memberModalTitle').textContent = `Edit Member (${m.memberCode})`;
      $('memId').value = m.id;
      $('memCode').value = m.memberCode;
      $('memFullName').value = m.fullName;
      $('memEmail').value = m.email;
      $('memPhone').value = m.phone || '';
      $('memDepartment').value = m.department;
      $('memType').value = m.memberType;
      $('memStatus').value = m.status;
      $('memMaxLimit').value = m.maxBorrowLimit;
      $('memSubmitBtn').textContent = 'Update Member';
    } else {
      $('memberModalTitle').textContent = 'Register Library Member';
      $('memId').value = '';
      $('memberForm').reset();
      $('memStatus').value = 'Active';
      $('memMaxLimit').value = 5;
      $('memSubmitBtn').textContent = 'Save Member';
    }
    openModal('memberModal');
  }

  async function handleMemberSubmit(e) {
    e.preventDefault();
    showInlineError('memberFormError', '');

    const id = $('memId').value;
    const payload = {
      memberCode: $('memCode').value.trim(),
      fullName: $('memFullName').value.trim(),
      email: $('memEmail').value.trim(),
      phone: $('memPhone').value.trim() || null,
      department: $('memDepartment').value.trim(),
      memberType: $('memType').value,
      status: $('memStatus').value,
      maxBorrowLimit: Number($('memMaxLimit').value)
    };

    try {
      if (id) {
        await apiRequest(`/api/members/${id}`, { method: 'PUT', body: JSON.stringify(payload) });
        showBanner(`Member "${payload.fullName}" updated.`);
      } else {
        await apiRequest('/api/members', { method: 'POST', body: JSON.stringify(payload) });
        showBanner(`Member "${payload.fullName}" registered.`);
      }
      closeModal('memberModal');
      await refreshAll();
    } catch (err) {
      showInlineError('memberFormError', err.message);
    }
  }

  // ---------- Modals & Forms: Circulation ----------
  async function openQuickBorrowModal({ resourceId = null, memberId = null } = {}) {
    showInlineError('quickBorrowError', '');
    await loadDeskDropdowns();

    if (resourceId) {
      $('qbResourceSelect').value = String(resourceId);
    }
    if (memberId) {
      $('qbMemberSelect').value = String(memberId);
    }
    $('qbNotes').value = '';
    syncDueDateFromSelect('qbResourceSelect', 'qbDueDate');
    openModal('quickBorrowModal');
  }

  async function submitBorrow({ resourceItemId, libraryMemberId, dueDate, notes, errorElementId, modalId = null }) {
    showInlineError(errorElementId, '');

    if (!resourceItemId || !libraryMemberId) {
      showInlineError(errorElementId, 'Please select both an active member and an available resource.');
      return;
    }

    try {
      const created = await apiRequest('/api/circulation', {
        method: 'POST',
        body: JSON.stringify({
          resourceItemId: Number(resourceItemId),
          libraryMemberId: Number(libraryMemberId),
          dueDate: dueDate ? `${dueDate}T17:00:00Z` : null,
          notes: notes ? notes.trim() : null
        })
      });
      if (modalId) closeModal(modalId);
      showBanner(`Checked out "${created.resourceTitle}" to ${created.memberName} (${created.referenceNumber}).`);
      await refreshAll();
    } catch (err) {
      showInlineError(errorElementId, err.message);
    }
  }

  function openReturnModal(logId) {
    const log = state.circulation.find(l => l.id === logId);
    if (!log) return;
    showInlineError('returnFormError', '');
    $('retLogId').value = log.id;
    $('returnSummaryText').textContent = `${log.referenceNumber} — "${log.resourceTitle}" borrowed by ${log.memberName}.`;
    $('retCondition').value = 'Good';
    $('retNotes').value = log.notes || '';
    openModal('returnModal');
  }

  async function handleReturnSubmit(e) {
    e.preventDefault();
    showInlineError('returnFormError', '');
    const id = $('retLogId').value;

    try {
      const result = await apiRequest(`/api/circulation/${id}/return`, {
        method: 'POST',
        body: JSON.stringify({
          conditionOnReturn: $('retCondition').value,
          notes: $('retNotes').value.trim() || null
        })
      });
      closeModal('returnModal');
      showBanner(`Circulation record ${result.referenceNumber} marked as ${result.status}.`);
      await refreshAll();
    } catch (err) {
      showInlineError('returnFormError', err.message);
    }
  }

  function openEditLogModal(logId) {
    const log = state.circulation.find(l => l.id === logId);
    if (!log) return;
    showInlineError('editLogError', '');
    $('editLogId').value = log.id;
    $('editLogSummary').textContent = `${log.referenceNumber} — "${log.resourceTitle}" (${log.memberName})`;
    $('editLogDueDate').value = toDateInputValue(new Date(log.dueDate));
    $('editLogStatus').value = log.storedStatus || (log.status === 'Overdue' ? 'Borrowed' : log.status);
    $('editLogCondition').value = log.conditionOnReturn || '';
    $('editLogNotes').value = log.notes || '';
    openModal('editLogModal');
  }

  async function handleEditLogSubmit(e) {
    e.preventDefault();
    showInlineError('editLogError', '');
    const id = $('editLogId').value;

    try {
      const updated = await apiRequest(`/api/circulation/${id}`, {
        method: 'PUT',
        body: JSON.stringify({
          dueDate: `${$('editLogDueDate').value}T17:00:00Z`,
          status: $('editLogStatus').value,
          conditionOnReturn: $('editLogCondition').value || null,
          notes: $('editLogNotes').value.trim() || null
        })
      });
      closeModal('editLogModal');
      showBanner(`Circulation record ${updated.referenceNumber} updated.`);
      await refreshAll();
    } catch (err) {
      showInlineError('editLogError', err.message);
    }
  }

  // ---------- Modal: Delete ----------
  function openDeleteModal(entityType, id, message) {
    state.pendingDelete = { entityType, id };
    showInlineError('deleteFormError', '');
    $('deleteMessage').textContent = message;
    openModal('deleteModal');
  }

  async function handleConfirmDelete() {
    if (!state.pendingDelete) return;
    showInlineError('deleteFormError', '');

    const { entityType, id } = state.pendingDelete;
    const endpoints = {
      category: `/api/categories/${id}`,
      resource: `/api/resources/${id}`,
      member: `/api/members/${id}`,
      circulation: `/api/circulation/${id}`
    };

    try {
      await apiRequest(endpoints[entityType], { method: 'DELETE' });
      closeModal('deleteModal');
      state.pendingDelete = null;
      showBanner('Record deleted successfully.');
      await refreshAll();
    } catch (err) {
      showInlineError('deleteFormError', err.message);
    }
  }

  // ---------- Real-Time SSE Subscription ----------
  function connectRealtimeEvents() {
    if (typeof EventSource === 'undefined') return;

    const es = new EventSource('/api/events');
    let refreshTimer = null;

    es.addEventListener('change', () => {
      clearTimeout(refreshTimer);
      refreshTimer = setTimeout(() => {
        refreshAll();
      }, 150);
    });

    es.onerror = () => {
      // EventSource reconnects automatically.
    };
  }

  // ---------- Event Wiring ----------
  function wireEvents() {
    document.querySelectorAll('.subnav-item').forEach(btn => {
      btn.addEventListener('click', () => switchTab(btn.dataset.tab));
    });

    $('brandHomeLink').addEventListener('click', e => {
      e.preventDefault();
      switchTab('catalog');
    });

    $('topDeskLink').addEventListener('click', () => switchTab('circulation'));
    $('headerAddResourceBtn').addEventListener('click', () => openResourceModal(null));
    $('headerQuickBorrowBtn').addEventListener('click', () => openQuickBorrowModal());

    // Welcome feature cards
    $('welcomeCardCatalog').addEventListener('click', () => {
      $('activeShelfPanel').scrollIntoView({ behavior: 'smooth', block: 'start' });
    });
    $('welcomeCardCirculation').addEventListener('click', () => switchTab('circulation'));
    $('welcomeCardMembers').addEventListener('click', () => switchTab('members'));
    $('btnManageCatsShortcut').addEventListener('click', () => switchTab('categories'));

    // Global header search
    $('globalSearchForm').addEventListener('submit', e => {
      e.preventDefault();
      const scope = $('globalSearchScope').value;
      const query = $('globalSearchInput').value.trim();
      switchTab(scope);
      if (scope === 'catalog') {
        $('catalogSearch').value = query;
        loadResources();
      } else if (scope === 'categories') {
        $('categorySearch').value = query;
        loadCategories();
      } else if (scope === 'members') {
        $('memberSearch').value = query;
        loadMembers();
      } else if (scope === 'circulation') {
        $('circulationSearch').value = query;
        loadCirculation();
      }
    });

    // Jump to quick filter links
    document.querySelectorAll('.jump-link').forEach(link => {
      link.addEventListener('click', () => {
        const filter = link.dataset.quickFilter;
        state.quickFilter = filter;
        document.querySelectorAll('.jump-link').forEach(l => l.classList.toggle('active', l === link));

        if (filter === 'all') {
          $('catalogTypeFilter').value = 'All';
          $('catalogAvailableOnly').checked = false;
        } else if (filter === 'available') {
          $('catalogTypeFilter').value = 'All';
          $('catalogAvailableOnly').checked = true;
        } else {
          $('catalogTypeFilter').value = filter;
          $('catalogAvailableOnly').checked = false;
        }
        loadResources();
      });
    });

    // Carousel scroll arrows
    document.querySelectorAll('.carousel-arrow').forEach(arrow => {
      arrow.addEventListener('click', () => {
        const track = $(arrow.dataset.carousel);
        const dir = Number(arrow.dataset.dir) || 1;
        if (track) {
          track.scrollBy({ left: dir * 520, behavior: 'smooth' });
        }
      });
    });

    // Catalog filters & view switches
    $('catalogSearch').addEventListener('input', () => loadResources());
    $('catalogTypeFilter').addEventListener('change', () => loadResources());
    $('catalogAvailableOnly').addEventListener('change', () => loadResources());
    $('btnViewShelf').addEventListener('click', () => setCatalogView('shelf'));
    $('btnViewTable').addEventListener('click', () => setCatalogView('table'));
    $('seeAllPrimaryBtn').addEventListener('click', () => setCatalogView('table'));
    $('addResourceShelfLink').addEventListener('click', () => openResourceModal(null));

    // Category, Member, Circulation filters
    $('categorySearch').addEventListener('input', () => loadCategories());
    $('memberSearch').addEventListener('input', () => loadMembers());
    $('memberTypeFilter').addEventListener('change', () => loadMembers());
    $('memberStatusFilter').addEventListener('change', () => loadMembers());
    $('circulationSearch').addEventListener('input', () => loadCirculation());

    $('circulationStatusTabs').querySelectorAll('.filter-link').forEach(tab => {
      tab.addEventListener('click', () => {
        state.circulationStatus = tab.dataset.status;
        $('circulationStatusTabs').querySelectorAll('.filter-link').forEach(t =>
          t.classList.toggle('active', t === tab));
        loadCirculation();
      });
    });

    // Add buttons
    $('btnAddCategory').addEventListener('click', () => openCategoryModal(null));
    $('btnAddResource').addEventListener('click', () => openResourceModal(null));
    $('btnAddMember').addEventListener('click', () => openMemberModal(null));

    // Form submissions
    $('categoryForm').addEventListener('submit', handleCategorySubmit);
    $('resourceForm').addEventListener('submit', handleResourceSubmit);
    $('memberForm').addEventListener('submit', handleMemberSubmit);
    $('returnForm').addEventListener('submit', handleReturnSubmit);
    $('editLogForm').addEventListener('submit', handleEditLogSubmit);
    $('confirmDeleteBtn').addEventListener('click', handleConfirmDelete);

    $('deskResourceSelect').addEventListener('change', () =>
      syncDueDateFromSelect('deskResourceSelect', 'deskDueDate'));
    $('qbResourceSelect').addEventListener('change', () =>
      syncDueDateFromSelect('qbResourceSelect', 'qbDueDate'));

    $('deskBorrowForm').addEventListener('submit', async e => {
      e.preventDefault();
      await submitBorrow({
        resourceItemId: $('deskResourceSelect').value,
        libraryMemberId: $('deskMemberSelect').value,
        dueDate: $('deskDueDate').value,
        notes: $('deskNotes').value,
        errorElementId: 'deskBorrowError'
      });
      if ($('deskBorrowError').classList.contains('hidden')) {
        $('deskNotes').value = '';
      }
    });

    $('quickBorrowForm').addEventListener('submit', async e => {
      e.preventDefault();
      await submitBorrow({
        resourceItemId: $('qbResourceSelect').value,
        libraryMemberId: $('qbMemberSelect').value,
        dueDate: $('qbDueDate').value,
        notes: $('qbNotes').value,
        errorElementId: 'quickBorrowError',
        modalId: 'quickBorrowModal'
      });
    });

    // Modal closing
    document.querySelectorAll('[data-close-modal]').forEach(btn => {
      btn.addEventListener('click', () => closeModal(btn.dataset.closeModal));
    });
    document.querySelectorAll('.modal-backdrop').forEach(backdrop => {
      backdrop.addEventListener('click', e => {
        if (e.target === backdrop) backdrop.classList.add('hidden');
      });
    });
    document.addEventListener('keydown', e => {
      if (e.key === 'Escape') {
        document.querySelectorAll('.modal-backdrop:not(.hidden)').forEach(m => m.classList.add('hidden'));
      }
    });

    window.addEventListener('resize', positionShelfCaret);
    const stacksWrap = document.querySelector('.stacks-strip-wrap');
    if (stacksWrap) {
      stacksWrap.addEventListener('scroll', positionShelfCaret);
    }
  }

  // ---------- Bootstrap ----------
  document.addEventListener('DOMContentLoaded', async () => {
    wireEvents();
    await refreshAll();
    connectRealtimeEvents();
  });
})();

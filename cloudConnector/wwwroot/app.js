// API Base URL
// Dynamically determine API base URL based on current location
// In development: use http://localhost:5270
// In production: use https://yourdomain.com
const API_BASE_URL = window.location.protocol === 'https:' 
    ? `https://${window.location.hostname}:7047/api/github`
    : `http://${window.location.hostname}:5270/api/github`;

// Elements
const loadingEl = document.getElementById('loading');
const errorEl = document.getElementById('error');
const successEl = document.getElementById('success');
const resultsEl = document.getElementById('results');

// Tab functionality
document.querySelectorAll('.tab-btn').forEach(btn => {
    btn.addEventListener('click', function() {
        const tabName = this.getAttribute('data-tab');
        switchTab(tabName);
    });
});

function switchTab(tabName) {
    // Hide all tabs
    document.querySelectorAll('.tab-content').forEach(tab => {
        tab.classList.remove('active');
    });

    // Deactivate all buttons
    document.querySelectorAll('.tab-btn').forEach(btn => {
        btn.classList.remove('active');
    });

    // Show selected tab
    document.getElementById(`${tabName}-tab`).classList.add('active');
    document.querySelector(`[data-tab="${tabName}"]`).classList.add('active');

    // Clear results when switching tabs
    resultsEl.innerHTML = '';
}

// Show/Hide helpers
function showLoading() {
    loadingEl.classList.remove('hidden');
}

function hideLoading() {
    loadingEl.classList.add('hidden');
}

function showError(message) {
    errorEl.textContent = message;
    errorEl.classList.remove('hidden');
    setTimeout(() => {
        errorEl.classList.add('hidden');
    }, 5000);
}

function showSuccess(message) {
    successEl.textContent = message;
    successEl.classList.remove('hidden');
    setTimeout(() => {
        successEl.classList.add('hidden');
    }, 5000);
}

// Fetch helpers
async function fetchAPI(endpoint, options = {}) {
    try {
        showLoading();
        const response = await fetch(`${API_BASE_URL}${endpoint}`, {
            ...options,
            headers: {
                'Content-Type': 'application/json',
                ...options.headers
            }
        });

        if (!response.ok) {
            const errorData = await response.json();
            throw new Error(errorData.message || `HTTP Error: ${response.status}`);
        }

        return await response.json();
    } catch (error) {
        showError(error.message || 'An error occurred. Please try again.');
        throw error;
    } finally {
        hideLoading();
    }
}

// Search User Repositories
async function searchUserRepos() {
    const username = document.getElementById('username').value.trim();
    if (!username) {
        showError('Please enter a GitHub username');
        return;
    }

    try {
        const repos = await fetchAPI(`/repos/user/${username}`);
        displayRepositories(repos);
    } catch (error) {
        resultsEl.innerHTML = `
            <div class="empty-state">
                <div class="empty-state-icon">?</div>
                <div class="empty-state-title">User not found</div>
                <div class="empty-state-text">Could not find GitHub user "${username}"</div>
            </div>
        `;
    }
}

// Search Organization Repositories
async function searchOrgRepos() {
    const orgname = document.getElementById('orgname').value.trim();
    if (!orgname) {
        showError('Please enter an organization name');
        return;
    }

    try {
        const repos = await fetchAPI(`/repos/org/${orgname}`);
        displayRepositories(repos);
    } catch (error) {
        resultsEl.innerHTML = `
            <div class="empty-state">
                <div class="empty-state-icon">?</div>
                <div class="empty-state-title">Organization not found</div>
                <div class="empty-state-text">Could not find GitHub organization "${orgname}"</div>
            </div>
        `;
    }
}

// Search Repository Issues
async function searchIssues() {
    const owner = document.getElementById('issueOwner').value.trim();
    const repo = document.getElementById('issueRepo').value.trim();
    const state = document.getElementById('issueState').value;

    if (!owner || !repo) {
        showError('Please enter repository owner and name');
        return;
    }

    try {
        const issues = await fetchAPI(`/issues/${owner}/${repo}?state=${state}`);
        displayIssues(issues, state);
    } catch (error) {
        resultsEl.innerHTML = `
            <div class="empty-state">
                <div class="empty-state-icon">?</div>
                <div class="empty-state-title">Repository not found</div>
                <div class="empty-state-text">Could not find repository "${owner}/${repo}"</div>
            </div>
        `;
    }
}

// Create Issue
async function createIssue() {
    const owner = document.getElementById('createOwner').value.trim();
    const repo = document.getElementById('createRepo').value.trim();
    const title = document.getElementById('issueTitle').value.trim();
    const body = document.getElementById('issueBody').value.trim();

    if (!owner || !repo || !title) {
        showError('Please fill in owner, repository name, and issue title');
        return;
    }

    try {
        const issue = await fetchAPI(`/issues/${owner}/${repo}`, {
            method: 'POST',
            body: JSON.stringify({ title, body })
        });

        showSuccess(`Issue #${issue.number} created successfully!`);

        // Clear form
        document.getElementById('createOwner').value = '';
        document.getElementById('createRepo').value = '';
        document.getElementById('issueTitle').value = '';
        document.getElementById('issueBody').value = '';

        // Display created issue
        displayIssues([issue], 'open');
    } catch (error) {
        resultsEl.innerHTML = `
            <div class="empty-state">
                <div class="empty-state-icon">?</div>
                <div class="empty-state-title">Failed to create issue</div>
                <div class="empty-state-text">Check repository details and try again</div>
            </div>
        `;
    }
}

// Display Repositories
function displayRepositories(repos) {
    if (!repos || repos.length === 0) {
        resultsEl.innerHTML = `
            <div class="empty-state">
                <div class="empty-state-icon">??</div>
                <div class="empty-state-title">No repositories found</div>
                <div class="empty-state-text">Try searching for another user or organization</div>
            </div>
        `;
        return;
    }

    resultsEl.innerHTML = repos.map(repo => `
        <div class="card">
            <div class="card-header">
                <h3 class="card-title">${escapeHtml(repo.name)}</h3>
                <p class="card-subtitle">${escapeHtml(repo.fullName)}</p>
            </div>
            <div class="card-body">
                ${repo.description ? `
                    <div class="card-field">
                        <div class="card-label">Description</div>
                        <div class="card-value description">${escapeHtml(repo.description)}</div>
                    </div>
                ` : ''}

                <div class="card-field">
                    <div class="card-label">Visibility</div>
                    <div class="card-value">
                        ${repo.isPrivate ? '<span class="badge badge-private">Private</span>' : '<span class="badge badge-open">Public</span>'}
                    </div>
                </div>

                ${repo.hasIssues ? `
                    <div class="card-field">
                        <div class="card-label">Issues Enabled</div>
                        <div class="card-value">? Yes</div>
                    </div>
                ` : ''}

                <a href="${escapeHtml(repo.url)}" target="_blank" class="card-link">View on GitHub ?</a>
            </div>
            <div class="repo-stats">
                <div class="stat">
                    <div class="stat-value">? ${formatNumber(repo.stargazersCount)}</div>
                    <div class="stat-label">Stars</div>
                </div>
                <div class="stat">
                    <div class="stat-value">?? ${formatNumber(repo.forksCount)}</div>
                    <div class="stat-label">Forks</div>
                </div>
            </div>
        </div>
    `).join('');
}

// Display Issues
function displayIssues(issues, state) {
    if (!issues || issues.length === 0) {
        resultsEl.innerHTML = `
            <div class="empty-state">
                <div class="empty-state-icon">??</div>
                <div class="empty-state-title">No ${state} issues found</div>
                <div class="empty-state-text">This repository has no ${state} issues</div>
            </div>
        `;
        return;
    }

    resultsEl.innerHTML = issues.map(issue => `
        <div class="card">
            <div class="card-header">
                <h3 class="card-title">#${issue.number} ${escapeHtml(issue.title)}</h3>
                <p class="card-subtitle">by ${escapeHtml(issue.userLogin)}</p>
            </div>
            <div class="card-body">
                ${issue.body ? `
                    <div class="card-field">
                        <div class="card-label">Description</div>
                        <div class="card-value description">${escapeHtml(issue.body)}</div>
                    </div>
                ` : ''}

                <div class="card-field">
                    <div class="card-label">Status</div>
                    <div class="card-value">
                        <span class="badge ${issue.state === 'open' ? 'badge-open' : 'badge-closed'}">
                            ${issue.state.toUpperCase()}
                        </span>
                    </div>
                </div>

                <div class="card-field">
                    <div class="card-label">Created</div>
                    <div class="card-value">${formatDate(issue.createdAt)}</div>
                </div>

                ${issue.updatedAt && issue.updatedAt !== issue.createdAt ? `
                    <div class="card-field">
                        <div class="card-label">Updated</div>
                        <div class="card-value">${formatDate(issue.updatedAt)}</div>
                    </div>
                ` : ''}

                <a href="${escapeHtml(issue.url)}" target="_blank" class="card-link">View on GitHub ?</a>
            </div>
        </div>
    `).join('');
}

// Utility functions
function escapeHtml(text) {
    if (!text) return '';
    const map = {
        '&': '&amp;',
        '<': '&lt;',
        '>': '&gt;',
        '"': '&quot;',
        "'": '&#039;'
    };
    return text.replace(/[&<>"']/g, m => map[m]);
}

function formatNumber(num) {
    if (num >= 1000000) {
        return (num / 1000000).toFixed(1) + 'M';
    }
    if (num >= 1000) {
        return (num / 1000).toFixed(1) + 'K';
    }
    return num.toString();
}

function formatDate(dateString) {
    if (!dateString) return '';
    try {
        const date = new Date(dateString);
        return date.toLocaleDateString('en-US', {
            year: 'numeric',
            month: 'short',
            day: 'numeric',
            hour: '2-digit',
            minute: '2-digit'
        });
    } catch {
        return dateString;
    }
}

// Allow Enter key to submit
document.getElementById('username').addEventListener('keypress', function(e) {
    if (e.key === 'Enter') searchUserRepos();
});

document.getElementById('orgname').addEventListener('keypress', function(e) {
    if (e.key === 'Enter') searchOrgRepos();
});

document.getElementById('issueTitle').addEventListener('keypress', function(e) {
    if (e.key === 'Enter' && e.ctrlKey) createIssue();
});

// Initialize
document.addEventListener('DOMContentLoaded', function() {
    console.log('GitHub Cloud Connector UI loaded successfully');
});

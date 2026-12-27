using System;
using ScoreTracker.Domain.Models;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.SharedKernel.ValueTypes;

namespace ScoreTracker.Tests.TestData;

internal sealed class UserBuilder
{
    private Guid _id = Guid.NewGuid();
    private Name _name = Name.From("test-user");
    private bool _isPublic = true;
    private Name? _gameTag;
    private Uri _profileImage = new("https://example.invalid/avatar.png");
    private Name? _country;
    private UsState? _state;
    private Uri? _importedProfileImage;
    private bool _avatarIsPinned;

    public UserBuilder WithId(Guid id) { _id = id; return this; }
    public UserBuilder WithName(string name) { _name = Name.From(name); return this; }
    public UserBuilder WithName(Name name) { _name = name; return this; }
    public UserBuilder WithIsPublic(bool isPublic) { _isPublic = isPublic; return this; }
    public UserBuilder WithGameTag(string gameTag) { _gameTag = Name.From(gameTag); return this; }
    public UserBuilder WithProfileImage(Uri profileImage) { _profileImage = profileImage; return this; }
    public UserBuilder WithCountry(string country) { _country = Name.From(country); return this; }
    public UserBuilder FromState(string code)
    {
        _country = Places.UnitedStates;
        _state = UsState.From(code);
        return this;
    }

    public UserBuilder WithImportedProfileImage(Uri? imported) { _importedProfileImage = imported; return this; }
    public UserBuilder WithPinnedAvatar(Uri pinned)
    {
        _profileImage = pinned;
        _avatarIsPinned = true;
        return this;
    }

    public User Build() => new(_id, _name, _isPublic, _gameTag, _profileImage, _country,
        ImportedProfileImage: _importedProfileImage, AvatarIsPinned: _avatarIsPinned, State: _state);

    public static implicit operator User(UserBuilder b) => b.Build();
}
